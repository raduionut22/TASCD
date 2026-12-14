using System.Security.Claims;
using Cursuri.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Cursuri.Services;

// Singurul loc în care un cont al platformei devine identitatea sesiunii (un ClaimsPrincipal).
// Contul vine din registrul platformei; rolurile și subiectul vin din token-ul emis de Keycloak.
public static class UserPrincipal
{
    public static ClaimsPrincipal Create(IdentityRecord account, ClaimsPrincipal token)
    {
        // Claim-urile din token au ca issuer realm-ul Keycloak (http://localhost:8080/realms/universitate).
        var sub = token.FindFirst("sub")!;
        var keycloak = sub.Issuer;

        var claims = new List<Claim>
        {
            // Ce știe platforma: contul local, numele din registru și matricolul.
            new(ClaimTypes.NameIdentifier, account.IdentifierIn(Contexts.Cursuri)!, ClaimValueTypes.String, Contexts.Cursuri),
            new(ClaimTypes.Name, account.Attribute("nume")!, ClaimValueTypes.String, Contexts.Cursuri),
            // Ce spune Keycloak: cine s-a autentificat.
            new("sub", sub.Value, ClaimValueTypes.String, keycloak),
        };

        var matricol = account.IdentifierIn(Contexts.Secretariat);
        if (matricol is not null)
            claims.Add(new Claim("matricol", matricol, ClaimValueTypes.String, Contexts.Cursuri));

        // Rolurile vin din token (roles = rolurile clientului cursuri), nu din atributul "rol" al contului.
        foreach (var role in token.FindAll("roles"))
            claims.Add(new Claim(ClaimTypes.Role, role.Value, ClaimValueTypes.String, keycloak));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
