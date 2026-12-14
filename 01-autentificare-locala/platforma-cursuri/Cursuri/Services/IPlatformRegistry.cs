using Cursuri.Models;

namespace Cursuri.Services;

// Registrul conturilor platformei. Nu mai creează conturi, nu păstrează parole și nu schimbă roluri:
// toate acestea au trecut la Keycloak. Rămâne doar căutarea contului care corespunde unei identități.
public interface IPlatformRegistry
{
    IReadOnlyList<IdentityRecord> GetAll();
    IdentityRecord? FindByUsername(string username);
    IdentityRecord? FindByMatricol(string matricol);
}
