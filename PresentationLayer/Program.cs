
using InfrastructureLayer.Persistence.DbContexts;
using InfrastructureLayer.Persistence.Identity;
using InfrastructureLayer.Services;
using InfrastructureLayer.Settings;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PresentationLayer.Components;
using PresentationLayer.Components.Account;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

namespace PresentationLayer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

            builder.Services.AddCascadingAuthenticationState();
            builder.Services.AddScoped<IdentityUserAccessor>();
            builder.Services.AddScoped<IdentityRedirectManager>();
            builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

            builder.Services.AddAuthentication(options =>
                {
                    options.DefaultScheme = IdentityConstants.ApplicationScheme;
                    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
                })
                .AddIdentityCookies();

            builder.Services.AddHttpContextAccessor();
            builder.Services.Configure<DatabaseSettings>(builder.Configuration.GetSection(DatabaseSettings.SectionName));
            builder.Services.AddScoped<IRoleConnectionStringProvider, RoleConnectionStringProvider>();

            var databaseSettings = builder.Configuration
                .GetSection(DatabaseSettings.SectionName)
                .Get<DatabaseSettings>()
                ?? throw new InvalidOperationException($"Configuration section '{DatabaseSettings.SectionName}' is missing.");

            var identityConnection = databaseSettings.GetConnection(databaseSettings.IdentityConnectionKey);
            if (string.IsNullOrWhiteSpace(identityConnection))
            {
                throw new InvalidOperationException(
                    $"Identity connection string '{databaseSettings.IdentityConnectionKey}' is not configured.");
            }

            builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                var connectionStringProvider = serviceProvider.GetRequiredService<IRoleConnectionStringProvider>();
                var connectionString = connectionStringProvider.GetConnectionString();

                options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            });

            builder.Services.AddDbContext<ApplicationIdentityDbContext>(options =>
                options.UseSqlServer(identityConnection, sql =>
                    sql.MigrationsAssembly(typeof(ApplicationIdentityDbContext).Assembly.FullName)));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
                .AddEntityFrameworkStores<ApplicationIdentityDbContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders();

            builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseStaticFiles();
            app.UseAntiforgery();

            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            // Add additional endpoints required by the Identity /Account Razor components.
            app.MapAdditionalIdentityEndpoints();

            app.Run();
        }
    }
}
