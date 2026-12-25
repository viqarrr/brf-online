namespace BrfOnline.Entities;

public class Users
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string FullName { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public required Guid RoleId { get; set; }
    public required Guid DepartmentId { get; set; }

    public Roles? Role { get; set; }
    public Departements? Department { get; set; }
    public UsersAuth? Auth { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class UsersAuth
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid UserId { get; set; }
    public Users? User { get; set; }

    public required string Email { get; set; }

    public required string PasswordHash { get; set; }
    public required string Otp { get; set; }
    public DateTime? OtpExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

}