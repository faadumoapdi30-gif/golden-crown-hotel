using System.Security.Claims;
using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GoldenCrownHotel.Services;

public class ApplicationClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public ApplicationClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim("FullName", user.FullName));

        if (!string.IsNullOrWhiteSpace(user.JobTitle))
        {
            identity.AddClaim(new Claim("JobTitle", user.JobTitle));
        }

        return identity;
    }
}
