using System;
using System.Collections.Generic;
using System.Linq;
using InfrastructureLayer.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace InfrastructureLayer.Services;

public class RoleConnectionStringProvider : IRoleConnectionStringProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly DatabaseSettings _settings;
    private readonly IReadOnlyDictionary<string, string> _roleConnectionMap;

    public RoleConnectionStringProvider(IHttpContextAccessor httpContextAccessor, IOptions<DatabaseSettings> options)
    {
        _httpContextAccessor = httpContextAccessor;
        _settings = options.Value;

        _roleConnectionMap = _settings.RoleConnections
            .Where(rc => !string.IsNullOrWhiteSpace(rc.Role) && !string.IsNullOrWhiteSpace(rc.ConnectionKey))
            .GroupBy(rc => rc.Role, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First().ConnectionKey,
                StringComparer.OrdinalIgnoreCase);
    }

    public string GetConnectionString()
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            var defaultConnection = _settings.GetConnection(_settings.DefaultConnectionKey);
            return EnsureNotEmpty(defaultConnection, _settings.DefaultConnectionKey);
        }

        foreach (var mapping in _roleConnectionMap)
        {
            if (user.IsInRole(mapping.Key))
            {
                return EnsureNotEmpty(
                    _settings.GetConnection(mapping.Value),
                    mapping.Value);
            }
        }

        var fallbackConnection = _settings.GetConnection(_settings.DefaultConnectionKey);
        return EnsureNotEmpty(fallbackConnection, _settings.DefaultConnectionKey);
    }

    private static string EnsureNotEmpty(string? connectionString, string keyName)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{keyName}' is not configured.");
        }

        // Add AllowZeroDateTime=True to handle MySQL zero datetime values
        if (!connectionString.Contains("AllowZeroDateTime", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.Contains("ConvertZeroDateTime", StringComparison.OrdinalIgnoreCase))
        {
            var separator = connectionString.Contains(';') ? ";" : "";
            return $"{connectionString}{separator}AllowZeroDateTime=True;ConvertZeroDateTime=True";
        }

        return connectionString;
    }
}
