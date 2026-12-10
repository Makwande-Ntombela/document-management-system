using Microsoft.AspNetCore.Identity;

namespace DocumentManagement.Api.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
