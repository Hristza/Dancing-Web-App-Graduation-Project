using System.Security.Claims;
using DancingWebApp.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DancingWebApp.Infrastructure;

// Добавя името на потребителя в бисквитката за вход, за да се показва в менюто
// без допълнителна заявка към базата при всяко зареждане на страница.
public class AppClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    public const string FullNameClaim = "dancehub:full_name";
    public const string FirstNameClaim = "dancehub:first_name";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(FirstNameClaim, user.FirstName));
        identity.AddClaim(new Claim(FullNameClaim, user.FullName));
        return identity;
    }
}

public static class ClaimsPrincipalExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public static string DisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimsPrincipalFactory.FullNameClaim) ?? user.Identity?.Name ?? "";

    public static string FirstName(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimsPrincipalFactory.FirstNameClaim) ?? user.Identity?.Name ?? "";

    public static string Initials(this ClaimsPrincipal user) => Display.Initials(user.DisplayName());
}
