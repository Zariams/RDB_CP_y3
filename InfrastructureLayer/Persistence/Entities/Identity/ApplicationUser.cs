using Microsoft.AspNetCore.Identity;

namespace InfrastructureLayer.Persistence.Identity;

public class ApplicationUser : IdentityUser
{
    public int? TeacherId { get; set; }
    public int? StudentId { get; set; }
}

