using System.Security.Claims;
using InfrastructureLayer.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace InfrastructureLayer.Security
{
    public class ApplicationUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
    {
        public ApplicationUserClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IOptions<IdentityOptions> optionsAccessor)
            : base(userManager, roleManager, optionsAccessor)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            
            // Add StudentId claim if available
            if (user.StudentId.HasValue)
            {
                identity.AddClaim(new Claim("StudentId", user.StudentId.Value.ToString()));
            }
            
            // Add TeacherId claim if available
            if (user.TeacherId.HasValue)
            {
                identity.AddClaim(new Claim("TeacherId", user.TeacherId.Value.ToString()));
            }

            return identity;
        }
    }
}

