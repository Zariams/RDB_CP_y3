using System;
using System.Collections.Generic;
using System.Linq;

namespace InfrastructureLayer.Settings;

public sealed class DatabaseSettings
{
    public const string SectionName = "DatabaseSettings";

    public Dictionary<string, string> Connections { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<RoleConnectionMapping> RoleConnections { get; set; } = new();
    public List<IdentityRoleSetting> IdentityRoles { get; set; } = new();
    public string EncryptionKey { get; set; } = string.Empty;

    public string IdentityConnectionKey { get; set; } = "Identity";
    public string DefaultConnectionKey { get; set; } = "Default";
    public string? GetConnection(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        return Connections.TryGetValue(key, out var value) ? value : null;
    }

    public string? GetConnectionForRole(string role)
    {
        var mapping = RoleConnections.FirstOrDefault(rc =>
            string.Equals(rc.Role, role, StringComparison.OrdinalIgnoreCase));

        return mapping == null ? null : GetConnection(mapping.ConnectionKey);
    }

    public sealed class RoleConnectionMapping
    {
        public string Role { get; set; } = string.Empty;
        public string ConnectionKey { get; set; } = string.Empty;
    }

    public sealed class IdentityRoleSetting
    {
        public string Name { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
    }
}