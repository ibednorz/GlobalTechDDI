namespace GlobalTechDDI.Api.Models;

public class AclName
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class AclPolicy
{
    public int Id { get; set; }
    public string Policy { get; set; } = string.Empty;
}

public class AclRule
{
    public int Id { get; set; }
    public int? VlanId { get; set; }
    public bool DirectionIn { get; set; }
    public int? AclNameId { get; set; }
    public string? SourceIp { get; set; }
    public string? SourcePort { get; set; }
    public string? DestIp { get; set; }
    public string? DestPort { get; set; }
    public int? PolicyId { get; set; }
    public bool TcpSessionFilter { get; set; }
    public string? Comment { get; set; }
    public string? Editor { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }

    public Vlan? Vlan { get; set; }
    public AclName? AclNameRef { get; set; }
    public AclPolicy? PolicyRef { get; set; }
}
