using Cursuri.Models;

namespace Cursuri.Services;

public class InMemoryPlatformRegistry : IPlatformRegistry
{
    // Lista nu se mai modifică după pornire (fără înregistrare, schimbare de rol sau ștergere),
    // deci citirea ei simultană din toate cererile este sigură fără zăvor.
    private readonly IReadOnlyList<IdentityRecord> accounts =
    [
        Account("ana.popescu", "Ana Popescu", "student", "S2026001"),
        Account("mihai.dumitrescu", "Mihai Dumitrescu", "student", "S2026002"),
        Account("elena.dumitru", "Elena Dumitru", "student", "S2024017"),
        Account("andreea.vasile", "Andreea Vasile", "profesor", null),
        Account("victor.neagu", "Victor Neagu", "profesor", null),
        Account("ioana.marin", "Ioana Marin", "administrator", null),
    ];

    public IReadOnlyList<IdentityRecord> GetAll() => accounts;

    public IdentityRecord? FindByUsername(string username) =>
        accounts.FirstOrDefault(a => a.IdentifierIn(Contexts.Cursuri) == username);

    // Matricolul din token (student_id) vine din registrul Secretariatului, prin Keycloak.
    public IdentityRecord? FindByMatricol(string matricol) =>
        accounts.FirstOrDefault(a => string.Equals(a.IdentifierIn(Contexts.Secretariat), matricol, StringComparison.OrdinalIgnoreCase));

    private static IdentityRecord Account(string username, string name, string role, string? matricol)
    {
        var record = new IdentityRecord(Contexts.Cursuri);
        record.Identifiers.Add(new Identifier(Contexts.Cursuri, username));
        if (matricol is not null)
            record.Identifiers.Add(new Identifier(Contexts.Secretariat, matricol));
        record.Attributes.Add(new IdentityAttribute("nume", name, Contexts.Cursuri));
        // Copie istorică a rolului; sesiunea NU o mai folosește: rolurile vin din token (vezi UserPrincipal).
        record.Attributes.Add(new IdentityAttribute("rol", role, Contexts.Cursuri));
        return record;
    }
}
