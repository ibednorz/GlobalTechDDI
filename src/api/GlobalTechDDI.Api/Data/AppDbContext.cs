using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Auth & RBAC
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserNodeRole> UserNodeRoles => Set<UserNodeRole>();

    // Organization
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Node> Nodes => Set<Node>();

    // Audit
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // IPAM
    public DbSet<RoutingDomain> RoutingDomains => Set<RoutingDomain>();
    public DbSet<Network> Networks => Set<Network>();
    public DbSet<IpBand> IpBands => Set<IpBand>();
    public DbSet<IpRange> IpRanges => Set<IpRange>();
    public DbSet<IpRangeType> IpRangeTypes => Set<IpRangeType>();
    public DbSet<IpAddress> IpAddresses => Set<IpAddress>();
    public DbSet<Zone> Zones => Set<Zone>();

    // DNS
    public DbSet<DnsDomain> DnsDomains => Set<DnsDomain>();
    public DbSet<DnsRecord> DnsRecords => Set<DnsRecord>();
    public DbSet<DnsRecordType> DnsRecordTypes => Set<DnsRecordType>();
    public DbSet<DdnsZone> DdnsZones => Set<DdnsZone>();
    public DbSet<DdnsKey> DdnsKeys => Set<DdnsKey>();

    // DHCP
    public DbSet<DhcpServer> DhcpServers => Set<DhcpServer>();
    public DbSet<DhcpFailover> DhcpFailovers => Set<DhcpFailover>();
    public DbSet<SharedNetwork> SharedNetworks => Set<SharedNetwork>();
    public DbSet<DhcpParameter> DhcpParameters => Set<DhcpParameter>();
    public DbSet<DhcpOption> DhcpOptions => Set<DhcpOption>();
    public DbSet<DhcpSubOption> DhcpSubOptions => Set<DhcpSubOption>();
    public DbSet<DhcpParameterSet> DhcpParameterSets => Set<DhcpParameterSet>();
    public DbSet<DhcpParameterSetType> DhcpParameterSetTypes => Set<DhcpParameterSetType>();
    public DbSet<DhcpParameterSetParam> DhcpParameterSetParams => Set<DhcpParameterSetParam>();
    public DbSet<DhcpParameterSetOption> DhcpParameterSetOptions => Set<DhcpParameterSetOption>();
    public DbSet<DhcpExport> DhcpExports => Set<DhcpExport>();
    public DbSet<DhcpExportParameterSet> DhcpExportParameterSets => Set<DhcpExportParameterSet>();
    public DbSet<DhcpServerParameterSet> DhcpServerParameterSets => Set<DhcpServerParameterSet>();
    public DbSet<DhcpFailoverParameterSet> DhcpFailoverParameterSets => Set<DhcpFailoverParameterSet>();
    public DbSet<DhcpIpBandParameterSet> DhcpIpBandParameterSets => Set<DhcpIpBandParameterSet>();

    // VLANs
    public DbSet<Vlan> Vlans => Set<Vlan>();
    public DbSet<VlanType> VlanTypes => Set<VlanType>();
    public DbSet<VlanService> VlanServices => Set<VlanService>();

    // Devices
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceType> DeviceTypes => Set<DeviceType>();
    public DbSet<DeviceInterface> DeviceInterfaces => Set<DeviceInterface>();
    public DbSet<MacAddress> MacAddresses => Set<MacAddress>();
    public DbSet<Hostname> Hostnames => Set<Hostname>();

    // Import
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();

    // Scheduling
    public DbSet<ScheduledTask> ScheduledTasks => Set<ScheduledTask>();

    // ACL
    public DbSet<AclName> AclNames => Set<AclName>();
    public DbSet<AclPolicy> AclPolicies => Set<AclPolicy>();
    public DbSet<AclRule> AclRules => Set<AclRule>();

    // RADIUS
    public DbSet<RadiusMapping> RadiusMappings => Set<RadiusMapping>();

    // Profit Center
    public DbSet<ProfitCenter> ProfitCenters => Set<ProfitCenter>();

    // Connectivity Templates
    public DbSet<ConnectivityTemplate> ConnectivityTemplates => Set<ConnectivityTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // AppUser
        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
        });

        // Role
        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(r => r.Name).IsUnique();
        });

        // UserNodeRole
        modelBuilder.Entity<UserNodeRole>(e =>
        {
            e.HasOne(unr => unr.User)
                .WithMany(u => u.NodeRoles)
                .HasForeignKey(unr => unr.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(unr => unr.Node)
                .WithMany(n => n.UserNodeRoles)
                .HasForeignKey(unr => unr.NodeId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(unr => unr.Role)
                .WithMany(r => r.UserNodeRoles)
                .HasForeignKey(unr => unr.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(unr => new { unr.UserId, unr.NodeId, unr.RoleId }).IsUnique();
        });

        // AuditLog
        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasIndex(a => new { a.EntityType, a.EntityId });
            e.HasIndex(a => a.Timestamp);
            e.HasIndex(a => a.UserId);
        });

        // Node self-reference + soft-delete
        modelBuilder.Entity<Node>(e =>
        {
            e.HasOne(n => n.Parent)
                .WithMany(n => n.Children)
                .HasForeignKey(n => n.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(n => !n.Deleted);
        });

        // Network
        modelBuilder.Entity<Network>(e =>
        {
            e.HasOne(n => n.RoutingDomain)
                .WithMany(r => r.Networks)
                .HasForeignKey(n => n.RoutingDomainId);
            e.HasQueryFilter(n => !n.Deleted);
        });

        // IpBand
        modelBuilder.Entity<IpBand>(e =>
        {
            e.HasOne(b => b.Network)
                .WithMany(n => n.IpBands)
                .HasForeignKey(b => b.NetworkId);
            e.HasOne(b => b.Zone)
                .WithMany(z => z.IpBands)
                .HasForeignKey(b => b.ZoneId);
            e.HasQueryFilter(b => !b.Deleted);
        });

        // IpRange
        modelBuilder.Entity<IpRange>(e =>
        {
            e.HasOne(r => r.IpBand)
                .WithMany(b => b.IpRanges)
                .HasForeignKey(r => r.IpBandId);
            e.HasOne(r => r.Type)
                .WithMany()
                .HasForeignKey(r => r.TypeId);
            e.HasQueryFilter(r => !r.Deleted);
        });

        // IpAddress
        modelBuilder.Entity<IpAddress>(e =>
        {
            e.HasOne(a => a.IpRange)
                .WithMany(r => r.IpAddresses)
                .HasForeignKey(a => a.IpRangeId);
            e.HasOne(a => a.Parent)
                .WithMany()
                .HasForeignKey(a => a.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(a => !a.Deleted);
        });

        // DNS
        modelBuilder.Entity<DnsDomain>(e =>
        {
            e.HasIndex(d => new { d.Domain, d.CustomerId }).IsUnique();
            e.HasQueryFilter(d => !d.Deleted);
        });

        modelBuilder.Entity<DnsRecord>(e =>
        {
            e.HasOne(r => r.DnsDomain)
                .WithMany(d => d.Records)
                .HasForeignKey(r => r.DnsDomainId);
            e.HasOne(r => r.RecordType)
                .WithMany()
                .HasForeignKey(r => r.RecordTypeId);
            e.HasQueryFilter(r => !r.Deleted);
        });

        modelBuilder.Entity<DdnsZone>(e =>
        {
            e.HasOne(z => z.ForwardDomain)
                .WithMany()
                .HasForeignKey(z => z.ForwardDomainId);
            e.HasOne(z => z.Key)
                .WithMany()
                .HasForeignKey(z => z.KeyId);
            e.HasQueryFilter(z => !z.Deleted);
        });

        modelBuilder.Entity<DdnsKey>(e =>
        {
            e.HasIndex(k => k.Name).IsUnique();
            e.HasQueryFilter(k => !k.Deleted);
        });

        // DHCP
        modelBuilder.Entity<DhcpServer>(e =>
        {
            e.HasOne(s => s.Export)
                .WithMany()
                .HasForeignKey(s => s.ExportId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(s => !s.Deleted);
        });

        modelBuilder.Entity<DhcpFailover>(e =>
        {
            e.HasOne(f => f.PrimaryServer)
                .WithMany()
                .HasForeignKey(f => f.PrimaryServerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(f => f.SecondaryServer)
                .WithMany()
                .HasForeignKey(f => f.SecondaryServerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(f => !f.Deleted);
        });

        modelBuilder.Entity<SharedNetwork>(e =>
        {
            e.HasOne(s => s.Failover)
                .WithMany(f => f.SharedNetworks)
                .HasForeignKey(s => s.FailoverId);
            e.HasQueryFilter(s => !s.Deleted);
        });

        modelBuilder.Entity<DhcpParameterSet>(e =>
        {
            e.HasOne(p => p.SetType)
                .WithMany()
                .HasForeignKey(p => p.TypeId);
            e.HasQueryFilter(p => !p.Deleted);
        });

        modelBuilder.Entity<DhcpParameterSetParam>(e =>
        {
            e.HasOne(p => p.ParameterSet)
                .WithMany(ps => ps.Params)
                .HasForeignKey(p => p.ParameterSetId);
            e.HasOne(p => p.Parameter)
                .WithMany()
                .HasForeignKey(p => p.ParameterId);
        });

        modelBuilder.Entity<DhcpParameterSetOption>(e =>
        {
            e.HasOne(p => p.ParameterSet)
                .WithMany(ps => ps.Options)
                .HasForeignKey(p => p.ParameterSetId);
            e.HasOne(p => p.Option)
                .WithMany()
                .HasForeignKey(p => p.OptionId);
        });

        modelBuilder.Entity<DhcpSubOption>(e =>
        {
            e.HasOne(s => s.Option)
                .WithMany(o => o.SubOptions)
                .HasForeignKey(s => s.OptionId);
        });

        modelBuilder.Entity<DhcpExport>(e =>
        {
            e.HasOne(x => x.DdnsKey)
                .WithMany()
                .HasForeignKey(x => x.DdnsKeyId);
            e.HasQueryFilter(x => !x.Deleted);
        });

        modelBuilder.Entity<DhcpExportParameterSet>(e =>
        {
            e.HasOne(x => x.Export)
                .WithMany(ex => ex.ParameterSets)
                .HasForeignKey(x => x.ExportId);
            e.HasOne(x => x.ParameterSet)
                .WithMany()
                .HasForeignKey(x => x.ParameterSetId);
        });

        modelBuilder.Entity<DhcpServerParameterSet>(e =>
        {
            e.HasOne(x => x.Server)
                .WithMany(s => s.ParameterSets)
                .HasForeignKey(x => x.ServerId);
            e.HasOne(x => x.ParameterSet)
                .WithMany()
                .HasForeignKey(x => x.ParameterSetId);
        });

        modelBuilder.Entity<DhcpFailoverParameterSet>(e =>
        {
            e.HasOne(x => x.Failover)
                .WithMany(f => f.ParameterSets)
                .HasForeignKey(x => x.FailoverId);
            e.HasOne(x => x.ParameterSet)
                .WithMany()
                .HasForeignKey(x => x.ParameterSetId);
        });

        modelBuilder.Entity<DhcpIpBandParameterSet>(e =>
        {
            e.HasOne(x => x.IpBand)
                .WithMany(b => b.DhcpParameterSets)
                .HasForeignKey(x => x.IpBandId);
            e.HasOne(x => x.ParameterSet)
                .WithMany()
                .HasForeignKey(x => x.ParameterSetId);
        });

        // IpBand DHCP relationships
        modelBuilder.Entity<IpBand>(e2 =>
        {
            e2.HasOne(b => b.DhcpMainServer)
                .WithMany()
                .HasForeignKey(b => b.DhcpMainServerId)
                .OnDelete(DeleteBehavior.Restrict);
            e2.HasOne(b => b.DhcpBackupServer)
                .WithMany()
                .HasForeignKey(b => b.DhcpBackupServerId)
                .OnDelete(DeleteBehavior.Restrict);
            e2.HasOne(b => b.SharedNetwork)
                .WithMany(s => s.IpBands)
                .HasForeignKey(b => b.SharedNetworkId);
            e2.HasOne(b => b.Failover)
                .WithMany(f => f.IpBands)
                .HasForeignKey(b => b.FailoverId);
            e2.HasOne(b => b.DdnsKey)
                .WithMany()
                .HasForeignKey(b => b.DdnsKeyId);
        });

        // Seed DHCP parameter set types
        modelBuilder.Entity<DhcpParameterSetType>().HasData(
            new DhcpParameterSetType { Id = 1, Name = "Export" },
            new DhcpParameterSetType { Id = 2, Name = "Subnet" },
            new DhcpParameterSetType { Id = 3, Name = "Server" },
            new DhcpParameterSetType { Id = 4, Name = "Failover" },
            new DhcpParameterSetType { Id = 5, Name = "SharedNetwork" },
            new DhcpParameterSetType { Id = 6, Name = "Class" }
        );

        // VLAN
        modelBuilder.Entity<Vlan>(e =>
        {
            e.HasOne(v => v.Zone)
                .WithMany()
                .HasForeignKey(v => v.ZoneId);
            e.HasOne(v => v.Node)
                .WithMany()
                .HasForeignKey(v => v.NodeId);
            e.HasOne(v => v.Customer)
                .WithMany()
                .HasForeignKey(v => v.CustomerId);
            e.HasOne(v => v.Type)
                .WithMany()
                .HasForeignKey(v => v.TypeId);
            e.HasOne(v => v.Service)
                .WithMany()
                .HasForeignKey(v => v.ServiceId);
            e.HasIndex(v => new { v.Name, v.CustomerId }).IsUnique();
            e.HasQueryFilter(v => !v.Deleted);
        });

        // Seed VLAN types
        modelBuilder.Entity<VlanType>().HasData(
            new VlanType { Id = 1, Name = "Access", Description = "Access VLAN" },
            new VlanType { Id = 2, Name = "Trunk", Description = "Trunk VLAN" },
            new VlanType { Id = 3, Name = "Management", Description = "Management VLAN" },
            new VlanType { Id = 4, Name = "Voice", Description = "Voice VLAN" },
            new VlanType { Id = 5, Name = "Native", Description = "Native VLAN" }
        );

        // Seed VLAN services
        modelBuilder.Entity<VlanService>().HasData(
            new VlanService { Id = 1, Name = "Data", Description = "General data traffic" },
            new VlanService { Id = 2, Name = "VoIP", Description = "Voice over IP" },
            new VlanService { Id = 3, Name = "Video", Description = "Video/Streaming" },
            new VlanService { Id = 4, Name = "Guest", Description = "Guest access" },
            new VlanService { Id = 5, Name = "IoT", Description = "Internet of Things" }
        );

        // Device
        modelBuilder.Entity<Device>(e =>
        {
            e.HasOne(d => d.Parent)
                .WithMany()
                .HasForeignKey(d => d.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(d => !d.Deleted);
        });

        modelBuilder.Entity<DeviceInterface>(e =>
        {
            e.HasOne(i => i.Device)
                .WithMany(d => d.Interfaces)
                .HasForeignKey(i => i.DeviceId);
            e.HasOne(i => i.MacAddress)
                .WithMany()
                .HasForeignKey(i => i.MacAddressId);
            e.HasOne(i => i.IpAddress)
                .WithMany()
                .HasForeignKey(i => i.IpAddressId);
            e.HasOne(i => i.Hostname)
                .WithMany()
                .HasForeignKey(i => i.HostnameId);
            e.HasOne(i => i.Zone)
                .WithMany()
                .HasForeignKey(i => i.ZoneId);
            e.HasOne(i => i.Customer)
                .WithMany()
                .HasForeignKey(i => i.CustomerId);
            e.HasQueryFilter(i => !i.Deleted);
        });

        modelBuilder.Entity<MacAddress>(e =>
        {
            e.HasQueryFilter(m => !m.Deleted);
        });

        modelBuilder.Entity<Hostname>(e =>
        {
            e.HasOne(h => h.DnsDomain)
                .WithMany()
                .HasForeignKey(h => h.DnsDomainId);
            e.HasQueryFilter(h => !h.Deleted);
        });

        // Seed DNS record types
        modelBuilder.Entity<DnsRecordType>().HasData(
            new DnsRecordType { Id = 1, Name = "A", Details = "IPv4 address" },
            new DnsRecordType { Id = 2, Name = "AAAA", Details = "IPv6 address" },
            new DnsRecordType { Id = 3, Name = "CNAME", Details = "Canonical name" },
            new DnsRecordType { Id = 4, Name = "PTR", Details = "Pointer record" },
            new DnsRecordType { Id = 5, Name = "MX", Details = "Mail exchange" },
            new DnsRecordType { Id = 6, Name = "TXT", Details = "Text record" },
            new DnsRecordType { Id = 7, Name = "NS", Details = "Name server" },
            new DnsRecordType { Id = 8, Name = "SOA", Details = "Start of authority" },
            new DnsRecordType { Id = 9, Name = "SRV", Details = "Service locator" }
        );

        // Seed IP range types
        modelBuilder.Entity<IpRangeType>().HasData(
            new IpRangeType { Id = 1, Name = "Static", Description = "Statically assigned IPs" },
            new IpRangeType { Id = 2, Name = "Dynamic", Description = "DHCP dynamic pool" },
            new IpRangeType { Id = 3, Name = "Reserved", Description = "Reserved range" },
            new IpRangeType { Id = 4, Name = "Restricted", Description = "Restricted access" }
        );

        // Seed device types
        modelBuilder.Entity<DeviceType>().HasData(
            new DeviceType { Id = 1, Name = "Router", Category = "Network" },
            new DeviceType { Id = 2, Name = "Switch", Category = "Network" },
            new DeviceType { Id = 3, Name = "Server", Category = "Compute" },
            new DeviceType { Id = 4, Name = "WLAN AP", Category = "Network" },
            new DeviceType { Id = 5, Name = "Firewall", Category = "Security" },
            new DeviceType { Id = 6, Name = "Printer", Category = "Peripheral" },
            new DeviceType { Id = 7, Name = "Workstation", Category = "Compute" }
        );

        // ACL
        modelBuilder.Entity<AclRule>(e =>
        {
            e.HasOne(r => r.Vlan)
                .WithMany()
                .HasForeignKey(r => r.VlanId);
            e.HasOne(r => r.AclNameRef)
                .WithMany()
                .HasForeignKey(r => r.AclNameId);
            e.HasOne(r => r.PolicyRef)
                .WithMany()
                .HasForeignKey(r => r.PolicyId);
            e.HasQueryFilter(r => !r.Deleted);
        });

        // Seed ACL policies
        modelBuilder.Entity<AclPolicy>().HasData(
            new AclPolicy { Id = 1, Policy = "Permit" },
            new AclPolicy { Id = 2, Policy = "Deny" }
        );

        // RADIUS
        modelBuilder.Entity<RadiusMapping>(e =>
        {
            e.HasOne(r => r.Zone)
                .WithMany()
                .HasForeignKey(r => r.ZoneId);
        });

        // Profit Center
        modelBuilder.Entity<ProfitCenter>(e =>
        {
            e.HasOne(p => p.Customer)
                .WithMany()
                .HasForeignKey(p => p.CustomerId);
        });

        // Connectivity Template
        modelBuilder.Entity<ConnectivityTemplate>(e =>
        {
            e.HasOne(t => t.Customer)
                .WithMany()
                .HasForeignKey(t => t.CustomerId);
            e.HasQueryFilter(t => !t.Deleted);
        });

        // Seed roles (matching original msc_role pattern)
        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                Id = 1, Name = "Admin",
                WriteDeviceData = true, WriteMacAddress = true, WriteIpAddress = true,
                WriteHostname = true, WriteNetworkData = true, WriteDns = true,
                WriteZone = true, WriteVlan = true, DhcpWriteExport = true,
                DhcpWriteServer = true, DhcpWriteIpBand = true, DhcpWriteIpRange = true,
                WriteAdminArea = true, WriteRoutingDomain = true, AddNetwork = true,
                WriteRole = true, WriteNode = true, WriteUser = true,
                DeleteNode = true, DeleteUser = true, AssignNode = true,
                AssignUser = true, DhcpDdnsKeys = true
            },
            new Role
            {
                Id = 2, Name = "Operator",
                WriteDeviceData = true, WriteMacAddress = true, WriteIpAddress = true,
                WriteHostname = true, WriteNetworkData = true, WriteDns = true,
                WriteZone = true, WriteVlan = true, DhcpWriteExport = true,
                DhcpWriteServer = true, DhcpWriteIpBand = true, DhcpWriteIpRange = true,
                WriteAdminArea = false, WriteRoutingDomain = false, AddNetwork = false,
                WriteRole = false, WriteNode = false, WriteUser = false,
                DeleteNode = false, DeleteUser = false, AssignNode = false,
                AssignUser = false, DhcpDdnsKeys = true
            },
            new Role
            {
                Id = 3, Name = "Viewer",
                WriteDeviceData = false, WriteMacAddress = false, WriteIpAddress = false,
                WriteHostname = false, WriteNetworkData = false, WriteDns = false,
                WriteZone = false, WriteVlan = false, DhcpWriteExport = false,
                DhcpWriteServer = false, DhcpWriteIpBand = false, DhcpWriteIpRange = false,
                WriteAdminArea = false, WriteRoutingDomain = false, AddNetwork = false,
                WriteRole = false, WriteNode = false, WriteUser = false,
                DeleteNode = false, DeleteUser = false, AssignNode = false,
                AssignUser = false, DhcpDdnsKeys = false
            }
        );

    }
}
