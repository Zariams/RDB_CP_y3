using System;
using System.IO;
using InfrastructureLayer.Persistence.Identity;
using InfrastructureLayer.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace InfrastructureLayer.Persistence.DbContexts;

public class ApplicationIdentityDbContextFactory : IDesignTimeDbContextFactory<ApplicationIdentityDbContext>
{
    public ApplicationIdentityDbContext CreateDbContext(string[] args)
    {
        var basePath = Directory.GetCurrentDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile(Path.Combine("..", "PresentationLayer", "appsettings.json"), optional: true)
            .AddEnvironmentVariables()
            .Build();

        var databaseSettings = new DatabaseSettings();
        configuration.GetSection(DatabaseSettings.SectionName).Bind(databaseSettings);

        var connectionString = databaseSettings.GetConnection(databaseSettings.IdentityConnectionKey);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{databaseSettings.IdentityConnectionKey}' is not configured.");
        }

        // Add AllowZeroDateTime=True to handle MySQL zero datetime values
        if (!connectionString.Contains("AllowZeroDateTime", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.Contains("ConvertZeroDateTime", StringComparison.OrdinalIgnoreCase))
        {
            var separator = connectionString.Contains(';') ? ";" : "";
            connectionString = $"{connectionString}{separator}AllowZeroDateTime=True;ConvertZeroDateTime=True";
        }

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationIdentityDbContext>()
            .UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));

        return new ApplicationIdentityDbContext(optionsBuilder.Options, Options.Create(databaseSettings));
    }
}

