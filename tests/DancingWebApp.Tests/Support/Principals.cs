using System.Security.Claims;
using DancingWebApp.Data;

namespace DancingWebApp.Tests.Support;

// Създава влязъл потребител с дадена роля – за проверките на правата.
public static class Principals
{
    public static ClaimsPrincipal For(string userId, string role) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, role)],
            authenticationType: "Test"));

    public static ClaimsPrincipal Administrator() => For("admin", AppRoles.Administrator);
}
