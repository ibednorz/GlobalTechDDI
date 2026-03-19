namespace GlobalTechDDI.Api.Models;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Granular permission bits (matching original msc_role)
    public bool WriteDeviceData { get; set; }
    public bool WriteMacAddress { get; set; }
    public bool WriteIpAddress { get; set; }
    public bool WriteHostname { get; set; }
    public bool WriteNetworkData { get; set; }
    public bool WriteDns { get; set; }
    public bool WriteZone { get; set; }
    public bool WriteVlan { get; set; }
    public bool DhcpWriteExport { get; set; }
    public bool DhcpWriteServer { get; set; }
    public bool DhcpWriteIpBand { get; set; }
    public bool DhcpWriteIpRange { get; set; }
    public bool WriteAdminArea { get; set; }
    public bool WriteRoutingDomain { get; set; }
    public bool AddNetwork { get; set; }
    public bool WriteRole { get; set; }
    public bool WriteNode { get; set; }
    public bool WriteUser { get; set; }
    public bool DeleteNode { get; set; }
    public bool DeleteUser { get; set; }
    public bool AssignNode { get; set; }
    public bool AssignUser { get; set; }
    public bool DhcpDdnsKeys { get; set; }

    public ICollection<UserNodeRole> UserNodeRoles { get; set; } = [];
}
