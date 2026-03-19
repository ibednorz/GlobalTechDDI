using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Services;

public class AuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Call before SaveChanges to capture audit entries for tracked changes.
    /// Returns audit entries that need post-save processing (for generated IDs on insert).
    /// </summary>
    public List<AuditEntry> BeforeSaveChanges(int? userId, string? username)
    {
        _db.ChangeTracker.DetectChanges();
        var entries = new List<AuditEntry>();

        foreach (var entry in _db.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                continue;

            var entityType = entry.Entity.GetType().Name;

            // Only audit domain entities (skip junction tables without meaningful data)
            if (!IsAuditedEntity(entityType))
                continue;

            var auditEntry = new AuditEntry
            {
                EntityType = entityType,
                UserId = userId,
                Username = username,
                Operation = entry.State switch
                {
                    EntityState.Added => "Create",
                    EntityState.Modified => "Update",
                    EntityState.Deleted => "Delete",
                    _ => "Unknown"
                }
            };

            foreach (var prop in entry.Properties)
            {
                if (prop.IsTemporary)
                {
                    auditEntry.TemporaryProperties.Add(prop);
                    continue;
                }

                var propName = prop.Metadata.Name;
                if (propName == "Id" && entry.State == EntityState.Added)
                {
                    auditEntry.TemporaryProperties.Add(prop);
                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        auditEntry.NewValues[propName] = prop.CurrentValue;
                        break;
                    case EntityState.Deleted:
                        auditEntry.OldValues[propName] = prop.OriginalValue;
                        break;
                    case EntityState.Modified:
                        if (prop.IsModified && !Equals(prop.OriginalValue, prop.CurrentValue))
                        {
                            auditEntry.OldValues[propName] = prop.OriginalValue;
                            auditEntry.NewValues[propName] = prop.CurrentValue;
                            auditEntry.ChangedProperties.Add(propName);
                        }
                        break;
                }
            }

            // For soft-delete detection (Deleted = true update)
            if (entry.State == EntityState.Modified &&
                auditEntry.ChangedProperties.Contains("Deleted") &&
                entry.CurrentValues["Deleted"] is true)
            {
                auditEntry.Operation = "Delete";
            }

            // Skip if no real changes on update
            if (entry.State == EntityState.Modified && auditEntry.ChangedProperties.Count == 0)
                continue;

            entries.Add(auditEntry);
        }

        return entries;
    }

    /// <summary>
    /// Call after SaveChanges to persist audit entries (with generated IDs resolved).
    /// </summary>
    public async Task AfterSaveChanges(List<AuditEntry> entries)
    {
        if (entries.Count == 0) return;

        foreach (var entry in entries)
        {
            // Resolve temporary properties (generated IDs)
            foreach (var prop in entry.TemporaryProperties)
            {
                if (prop.Metadata.Name == "Id")
                    entry.EntityId = (int)(prop.CurrentValue ?? 0);
                else
                    entry.NewValues[prop.Metadata.Name] = prop.CurrentValue;
            }

            _db.AuditLogs.Add(entry.ToAuditLog());
        }

        await _db.SaveChangesAsync();
    }

    private static bool IsAuditedEntity(string entityType)
    {
        return entityType is "Network" or "IpBand" or "IpRange" or "IpAddress"
            or "DnsDomain" or "DnsRecord" or "DdnsZone" or "DdnsKey"
            or "DhcpServer" or "DhcpFailover" or "SharedNetwork" or "DhcpExport" or "DhcpParameterSet"
            or "Device" or "DeviceInterface" or "MacAddress" or "Hostname"
            or "Node" or "Customer" or "RoutingDomain" or "Zone"
            or "AppUser" or "Role" or "UserNodeRole";
    }
}

public class AuditEntry
{
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Operation { get; set; } = string.Empty;
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public Dictionary<string, object?> OldValues { get; } = new();
    public Dictionary<string, object?> NewValues { get; } = new();
    public List<string> ChangedProperties { get; } = new();
    public List<PropertyEntry> TemporaryProperties { get; } = new();

    public AuditLog ToAuditLog()
    {
        return new AuditLog
        {
            EntityType = EntityType,
            EntityId = EntityId,
            Operation = Operation,
            OldValues = OldValues.Count > 0 ? JsonSerializer.Serialize(OldValues) : null,
            NewValues = NewValues.Count > 0 ? JsonSerializer.Serialize(NewValues) : null,
            ChangedProperties = ChangedProperties.Count > 0 ? string.Join(",", ChangedProperties) : null,
            UserId = UserId,
            Username = Username,
            Timestamp = DateTime.UtcNow
        };
    }
}
