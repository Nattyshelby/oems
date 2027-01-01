using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Oems.Api.Data;
using Oems.Api.Dtos;
using Oems.Api.Middleware;
using Oems.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- Configuration (secrets live in appsettings.Development.json or user-secrets, never in Git) ----
var connectionString = builder.Configuration.GetConnectionString("OemsDb")
    ?? throw new InvalidOperationException("Connection string 'OemsDb' is missing. See appsettings.Example.json.");
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 characters. See appsettings.Example.json.");

// ---- Services ----
builder.Services.AddDbContext<OemsDbContext>(o => o.UseSqlServer(connectionString));
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<IStudentExamService, StudentExamService>();
builder.Services.AddScoped<IGradingService, GradingService>();
builder.Services.AddScoped<ISubmissionService, SubmissionService>();
builder.Services.AddScoped<IResultService, ResultService>();
builder.Services.AddScoped<IMonitoringService, MonitoringService>();
builder.Services.AddScoped<IAdminMonitoringService, AdminMonitoringService>();
builder.Services.AddHostedService<ExpiredAttemptSubmitter>();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o =>
    {
        // Consistent error body for validation problems: { "error": "...", "details": [...] }
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var messages = ctx.ModelState.Values.SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).ToList();
            return new BadRequestObjectResult(new ErrorResponse { Error = "Validation failed.", Details = messages });
        };
    });

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        o.Events = new JwtBearerEvents
        {
            // Runs on every protected request: a deactivated user is rejected at once (US-18),
            // and the role is re-read from the database so role changes apply immediately (US-19).
            OnTokenValidated = async ctx =>
            {
                var db = ctx.HttpContext.RequestServices.GetRequiredService<OemsDbContext>();
                if (!int.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                {
                    ctx.Fail("Invalid token.");
                    return;
                }

                var user = await db.Users.AsNoTracking().Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.UserId == userId);
                if (user is null || !user.IsActive)
                {
                    ctx.Fail("Account is deactivated or does not exist.");
                    return;
                }

                var identity = (ClaimsIdentity)ctx.Principal!.Identity!;
                foreach (var c in identity.FindAll(identity.RoleClaimType).ToList())
                    identity.RemoveClaim(c);
                identity.AddClaim(new Claim(identity.RoleClaimType, user.Role.RoleName));
            }
        };
    });
builder.Services.AddAuthorization();

// React dev server (Vite) runs on http://localhost:5173
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p
    .WithOrigins("http://localhost:5173", "http://localhost:3000")
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "OEMS API", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the token returned by POST /api/auth/login."
    });
    o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

var app = builder.Build();

// ---- Request pipeline ----
app.UseMiddleware<ExceptionHandlingMiddleware>(); // first, so it catches errors from everything below

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
