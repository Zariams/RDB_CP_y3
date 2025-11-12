using System;
using System.Collections.Generic;
using System.Linq;
using InfrastructureLayer.Persistence.Identity;
using InfrastructureLayer.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InfrastructureLayer.Persistence.DbContexts;

public class ApplicationIdentityDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly IReadOnlyCollection<IdentityRole> _seedRoles;

    public ApplicationIdentityDbContext(
        DbContextOptions<ApplicationIdentityDbContext> options,
        IOptions<DatabaseSettings> databaseOptions)
        : base(options)
    {
        var roles = databaseOptions?.Value?.IdentityRoles ?? new List<DatabaseSettings.IdentityRoleSetting>();

        _seedRoles = roles
            .Where(role => !string.IsNullOrWhiteSpace(role.Name) && !string.IsNullOrWhiteSpace(role.Id))
            .GroupBy(role => role.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var role = group.First();
                return new IdentityRole
                {
                    Id = role.Id,
                    Name = role.Name,
                    NormalizedName = role.Name.ToUpperInvariant()
                };
            })
            .ToArray();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        if (_seedRoles.Count > 0)
        {
            builder.Entity<IdentityRole>().HasData(_seedRoles);
        }
    }
}

