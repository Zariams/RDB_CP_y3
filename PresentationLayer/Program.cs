
using InfrastructureLayer.Persistence.DbContexts;
using InfrastructureLayer.Persistence.Identity;
using InfrastructureLayer.Services;
using InfrastructureLayer.Services.Interfaces;
using InfrastructureLayer.Settings;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authentication;
using ApplicationLayer.Services.Authorization;
using ApplicationLayer.Services.Authorization.Requirements;
using ApplicationLayer.Services.Authorization.Handlers;
using InfrastructureLayer.Security;
using PresentationLayer.Components;
using PresentationLayer.Components.Account;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using ApplicationLayer.Services.Public;
using ApplicationLayer.Services.Public.Impl;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using ApplicationLayer;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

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

            // Logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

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

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthorizationPolicies.TeacherOwnsDiscipline, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(OwnsDisciplineRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanManageTopic, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherManageTopicRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanManageClass, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherManageClassRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanManageClassResource, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherManageClassResourceRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanViewAndGradeSubmission, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherViewAndGradeSubmissionRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanRecordClassMark, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherRecordClassMarkRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanPropagateToDisciplineMark, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherPropagateToDisciplineMarkRequirement.Instance);
                });

                // Student policies
                options.AddPolicy(AuthorizationPolicies.StudentOwnsData, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentOwnsDataRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanSubmitToClass, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanSubmitToClassRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanDownloadClassResource, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanDownloadClassResourceRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanViewOwnMarks, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanViewOwnMarksRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanViewOwnSubmissions, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanViewOwnSubmissionsRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanViewOwnRatings, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanViewOwnRatingsRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanAccessDiscipline, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(new ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanAccessDisciplineRequirement());
                });
            });
            builder.Services.AddMemoryCache();
            builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
          
            // Theme service - Scoped to match IJSRuntime lifecycle
            builder.Services.AddScoped<PresentationLayer.Services.ThemeService>();
          
            builder.Services.AddScoped<IAuthorizationHandler, OwnsDisciplineHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, TeacherManageTopicHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, TeacherManageClassHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, TeacherManageClassResourceHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, TeacherViewAndGradeSubmissionHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, TeacherRecordClassMarkHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, TeacherPropagateToDisciplineMarkHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentOwnsDataHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentCanSubmitToClassHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentCanDownloadClassResourceHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentCanViewOwnMarksHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentCanViewOwnSubmissionsHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentCanViewOwnRatingsHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApplicationLayer.Services.Authorization.Handlers.Student.StudentCanAccessDisciplineHandler>();
            builder.Services.AddScoped<IClaimsTransformation, TeacherStudentClaimsTransformer>();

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

            var mySqlServerVersion = new MySqlServerVersion(new Version(8, 0, 34));

            builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                var connectionStringProvider = serviceProvider.GetRequiredService<IRoleConnectionStringProvider>();
                var connectionString = connectionStringProvider.GetConnectionString();

                options.UseMySql(connectionString, mySqlServerVersion)
                      .EnableDetailedErrors()
                      .EnableSensitiveDataLogging();
            });

            builder.Services.AddDbContext<ApplicationIdentityDbContext>(options =>
                options.UseMySql(identityConnection, mySqlServerVersion)
                       .EnableDetailedErrors()
                       .EnableSensitiveDataLogging());
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationIdentityDbContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders();
            
            // Explicitly register role store for IdentityRole
            builder.Services.AddScoped<IRoleStore<IdentityRole>, RoleStore<IdentityRole, ApplicationIdentityDbContext>>();
            
            // Register RoleManager with all required dependencies
            builder.Services.AddScoped<RoleManager<IdentityRole>>(sp =>
            {
                var roleStore = sp.GetRequiredService<IRoleStore<IdentityRole>>();
                var roleValidators = sp.GetServices<IRoleValidator<IdentityRole>>();
                var keyNormalizer = sp.GetService<ILookupNormalizer>();
                var errors = sp.GetService<IdentityErrorDescriber>();
                var logger = sp.GetService<ILogger<RoleManager<IdentityRole>>>();
                
                return new RoleManager<IdentityRole>(
                    roleStore,
                    roleValidators,
                    keyNormalizer ?? new UpperInvariantLookupNormalizer(),
                    errors ?? new IdentityErrorDescriber(),
                    logger ?? sp.GetRequiredService<ILoggerFactory>().CreateLogger<RoleManager<IdentityRole>>());
            });

            builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

            // Register custom claims principal factory to include roles and StudentId/TeacherId
            builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, InfrastructureLayer.Security.ApplicationUserClaimsPrincipalFactory>();

            // Register repositories and Unit of Work
            builder.Services.AddApplicationPersistenceServices();

            // Guest application services (read-only)
            builder.Services.AddScoped<IOrganizationBrowseAppService, OrganizationBrowseAppService>();
            builder.Services.AddScoped<ICurriculumBrowseAppService, CurriculumBrowseAppService>();
            builder.Services.AddScoped<IDisciplineCatalogAppService, DisciplineCatalogAppService>();

            var app = builder.Build();

            var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("uk") };
            var requestLocalizationOptions = new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture("en"),
                SupportedCultures = supportedCultures,
                SupportedUICultures = supportedCultures
            };
            app.UseRequestLocalization(requestLocalizationOptions);

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
                app.UseDeveloperExceptionPage();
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

            // Debug endpoints
            app.MapGet("/debug/ping", () => Results.Ok(new { ok = true, time = DateTimeOffset.UtcNow }));
            app.MapGet("/debug/env", (IWebHostEnvironment env) => Results.Ok(new { env.EnvironmentName, env.ApplicationName, env.ContentRootPath }));

            // File download endpoints
            app.MapGet("/api/submissions/{submissionId:int}/attachments/{attachmentId:int}/download",
                async (int submissionId, int attachmentId, 
                    DomainLayer.Interfaces.IUnitOfWork unitOfWork,
                    IFileStorageService fileStorage,
                    System.Security.Claims.ClaimsPrincipal user) =>
                {
                    var attachment = await unitOfWork.StudentSubmissionAttachments.GetByIdAsync(attachmentId, CancellationToken.None);
                    if (attachment == null || attachment.SubmissionId != submissionId)
                    {
                        return Results.NotFound();
                    }

                    // Verify the user owns the submission
                    var submission = await unitOfWork.StudentSubmissions.GetByIdAsync(submissionId, CancellationToken.None);
                    if (submission == null)
                    {
                        return Results.NotFound();
                    }

                    var studentIdClaim = user.FindFirst("StudentId");
                    if (studentIdClaim == null || !int.TryParse(studentIdClaim.Value, out var studentId) || submission.StudentId != studentId)
                    {
                        return Results.Forbid();
                    }

                    try
                    {
                        var stream = await fileStorage.OpenReadAsync(attachment.FilePath, CancellationToken.None);
                        return Results.File(stream, attachment.ContentType, attachment.FileName);
                    }
                    catch (System.IO.FileNotFoundException)
                    {
                        return Results.NotFound();
                    }
                })
                .RequireAuthorization();

            // Add additional endpoints required by the Identity /Account Razor components.
            app.MapAdditionalIdentityEndpoints();

            app.Run();
        }
    }
}
