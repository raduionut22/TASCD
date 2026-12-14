using Cursuri.Models;
using Cursuri.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cursuri.Controllers;

// Pagina Users a devenit read-only: crearea conturilor, rolurile, parolele și dezactivarea
// se fac acum în Keycloak. Platforma doar arată ce conturi are și ce a primit la ultima autentificare.
[Authorize(Roles = "administrator")]
public class AdminController(IPlatformRegistry platform, ISecretariatRegistry secretariat, SignInLog signIns) : Controller
{
    public IActionResult Users()
    {
        var rows = platform.GetAll()
            .Select(account => new UserRow(
                account,
                CheckWithSecretariat(account),
                signIns.Find(account.IdentifierIn(Contexts.Cursuri)!)))
            .ToList();
        return View(rows);
    }

    // Păstrăm verificarea cu registrul secretariatului: arată conturile platformei care nu mai corespund
    // unui student din registru (de exemplu, un matricol expirat), pe care Keycloak nu le vede.
    private string CheckWithSecretariat(IdentityRecord account)
    {
        var matricol = account.IdentifierIn(Contexts.Secretariat);
        if (matricol is null)
            return "-";
        var student = secretariat.FindByMatricol(matricol);
        if (student is null)
            return "Unknown matricol";
        return student.Attribute("nume") == account.Attribute("nume") ? "Matches" : "Name differs";
    }
}
