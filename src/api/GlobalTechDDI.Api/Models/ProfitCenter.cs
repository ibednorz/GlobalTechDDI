namespace GlobalTechDDI.Api.Models;

public class ProfitCenter
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Abbreviation { get; set; }
    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }
}
