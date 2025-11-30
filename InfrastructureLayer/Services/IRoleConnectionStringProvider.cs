namespace InfrastructureLayer.Services;

/// <summary>
/// Provider for database connection strings based on user roles.
/// This is an Infrastructure-specific service and does not need to be in ApplicationLayer.
/// </summary>
public interface IRoleConnectionStringProvider
{
    string GetConnectionString();
}

