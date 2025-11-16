using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class OwnsDisciplineRequirement : IAuthorizationRequirement
    {
        public static readonly OwnsDisciplineRequirement Instance = new();
        private OwnsDisciplineRequirement() { }
    }
}


