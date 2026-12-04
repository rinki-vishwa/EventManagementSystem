using Microsoft.AspNetCore.Identity;

namespace EventManagementSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}
