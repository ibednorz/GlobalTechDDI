namespace GlobalTechDDI.Api.Models;

public class RoutingDomain
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? NodeId { get; set; }
    public int? CustomerId { get; set; }

    public Node? Node { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<Network> Networks { get; set; } = [];
}
