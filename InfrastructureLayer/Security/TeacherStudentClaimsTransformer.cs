using System.Security.Claims;
using InfrastructureLayer.Persistence.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace InfrastructureLayer.Security
{
    public sealed class TeacherStudentClaimsTransformer : IClaimsTransformation
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public TeacherStudentClaimsTransformer(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            if (principal?.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
            {
                return principal;
            }

            // Avoid duplicating claims
            var hasTeacherClaim = identity.HasClaim(c => c.Type == "TeacherId");
            var hasStudentClaim = identity.HasClaim(c => c.Type == "StudentId");
            if (hasTeacherClaim && hasStudentClaim)
            {
                return principal;
            }

            var user = await _userManager.GetUserAsync(principal);
            if (user == null)
            {
                return principal;
            }

            // Use the same authentication type so claims flow into the auth cookie
            var authType = identity.AuthenticationType ?? IdentityConstants.ApplicationScheme;

            var claimsToAdd = new List<Claim>(2);
            if (!hasTeacherClaim && user.TeacherId.HasValue)
            {
                claimsToAdd.Add(new Claim("TeacherId", user.TeacherId.Value.ToString()));
            }
            if (!hasStudentClaim && user.StudentId.HasValue)
            {
                claimsToAdd.Add(new Claim("StudentId", user.StudentId.Value.ToString()));
            }

            if (claimsToAdd.Count > 0)
            {
                identity.AddClaims(claimsToAdd);
            }

            return principal;
        }
    }
}


