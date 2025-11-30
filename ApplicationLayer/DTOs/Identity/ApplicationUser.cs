using Microsoft.AspNetCore.Identity;

namespace ApplicationLayer.DTOs.Identity;

public class ApplicationUser : IdentityUser
{
    public int? TeacherId { get; set; }
    public int? StudentId { get; set; }
}

