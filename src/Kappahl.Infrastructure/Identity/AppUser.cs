using Microsoft.AspNetCore.Identity;

namespace Kappahl.Infrastructure.Identity;

public class AppUser : IdentityUser<Guid>
{
    public Guid? StoreId { get; set; }
    public bool IsActive { get; set; } = true;
}
