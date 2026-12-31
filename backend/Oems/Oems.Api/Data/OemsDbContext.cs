using Microsoft.EntityFrameworkCore;
using Oems.Api.Models;

namespace Oems.Api.Data;

/// <summary>
/// Maps the entity classes to the tables created by database/OEMS_Database_Script.sql.
/// The database is created by that script, not by EF migrations.
/// </summary>
public class OemsDbContext : DbContext
{
    public OemsDbContext(DbContextOptions<OemsDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<ExamAssignment> ExamAssignments => Set<ExamAssignment>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<Result> Results => Set<Result>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Role>().ToTable("Role");
        b.Entity<User>().ToTable("Users");
        b.Entity<Exam>().ToTable("Exam");
        b.Entity<Question>().ToTable("Question");
        b.Entity<QuestionOption>().ToTable("QuestionOption");
        b.Entity<ExamAssignment>().ToTable("ExamAssignment");
        b.Entity<Attempt>().ToTable("Attempt");
        // Answer has the trigger TR_Answer_SameExam. SQL Server does not allow EF Core's default
        // "UPDATE ... OUTPUT" on a table with a trigger, so that clause is switched off for this table.
        b.Entity<Answer>().ToTable("Answer", t => t.UseSqlOutputClause(false));
        b.Entity<Result>().ToTable("Result");
        b.Entity<ActivityLog>().ToTable("ActivityLog");
        b.Entity<ErrorLog>().ToTable("ErrorLog");

        // Primary key whose name does not follow the ClassNameId convention
        b.Entity<QuestionOption>().HasKey(x => x.OptionId);

        // Composite primary keys of the two associating tables
        b.Entity<ExamAssignment>().HasKey(x => new { x.ExamId, x.StudentId });
        b.Entity<Answer>().HasKey(x => new { x.AttemptId, x.QuestionId });

        // Decimal precision must match the SQL columns
        b.Entity<Exam>().Property(x => x.PassingMark).HasPrecision(6, 2);
        b.Entity<Question>().Property(x => x.Marks).HasPrecision(5, 2);
        b.Entity<Result>().Property(x => x.ObtainedMarks).HasPrecision(7, 2);
        b.Entity<Result>().Property(x => x.TotalMarks).HasPrecision(7, 2);

        // Relationships whose foreign keys are not named by convention
        b.Entity<Exam>().HasOne(x => x.Instructor).WithMany().HasForeignKey(x => x.InstructorId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<ExamAssignment>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Attempt>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Attempt>().HasOne(x => x.Exam).WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Answer>().HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Result>().HasOne(x => x.Attempt).WithOne(x => x.Result).HasForeignKey<Result>(x => x.AttemptId);
    }
}
