namespace GlobalTechDDI.Api.Models;

public class Node
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public int? CustomerId { get; set; }
    public string? Cn { get; set; }
    public string? Mail { get; set; }
    public string? CountryCode { get; set; }
    public bool External { get; set; }
    public bool Branch { get; set; }
    public bool Deleted { get; set; }

    public Node? Parent { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<Node> Children { get; set; } = [];
    public ICollection<UserNodeRole> UserNodeRoles { get; set; } = [];
}
