namespace Oems.Api.Models;

/// <summary>Student, Instructor or Administrator (table Role).</summary>
public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;

    public List<User> Users { get; set; } = new();
}
