namespace GlobalTechDDI.Api.Models;

public class UserNodeRole
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int NodeId { get; set; }
    public int RoleId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Editor { get; set; }

    public AppUser User { get; set; } = null!;
    public Node Node { get; set; } = null!;
    public Role Role { get; set; } = null!;
}
