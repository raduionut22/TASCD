using Cursuri.Models;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Cursuri.Services;

// Legătura dintre o identitate Keycloak și un cont al platformei. Keycloak spune CINE este utilizatorul
// (și ce roluri are); platforma decide în continuare CĂRUI cont local îi corespunde.
public static class AccountMapping
{
    public static Task OnTokenValidated(TokenValidatedContext context)
    {
        var token = context.Principal!;
        var platform = context.HttpContext.RequestServices.GetRequiredService<IPlatformRegistry>();

        // Studenții au matricolul (student_id) în token, venit din registrul Secretariatului: după el îi căutăm.
        // Personalul (profesori, administratori) nu are matricol, deci îl căutăm după numele de utilizator.
        var studentId = token.FindFirst("student_id")?.Value;
        var username = token.FindFirst("preferred_username")?.Value;
        var account = studentId is not null
            ? platform.FindByMatricol(studentId)
            : username is not null ? platform.FindByUsername(username) : null;

        if (account is null)
        {
            // Decizie: identitatea este validă (Keycloak a autentificat-o), dar platforma nu are un cont pentru ea.
            // Nu creăm automat un cont (asta ar fi o înregistrare ascunsă, pe care tocmai am eliminat-o) și nu
            // aruncăm o eroare generică (context.Fail ar duce la o pagină de excepție greu de înțeles).
            // Oprim procesarea (HandleResponse), NU emitem cookie-ul platformei și trimitem utilizatorul pe o
            // pagină care explică situația. Sesiunea Keycloak rămâne deschisă, așa că pagina oferă și deconectarea
            // din Keycloak.
            context.HandleResponse();
            var who = Uri.EscapeDataString(studentId ?? username ?? "");
            context.Response.Redirect($"/Account/NoAccount?who={who}");
            return Task.CompletedTask;
        }

        var principal = UserPrincipal.Create(account, token);
        context.Principal = principal;

        // Pentru pagina Users (read-only): ultimele roluri primite în token și momentul autentificării.
        context.HttpContext.RequestServices.GetRequiredService<SignInLog>()
            .Record(account.IdentifierIn(Contexts.Cursuri)!, token.FindAll("roles").Select(c => c.Value).ToList());

        return Task.CompletedTask;
    }
}
