namespace BrfOnline.Entities;

public class Departements
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Users> Users { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}