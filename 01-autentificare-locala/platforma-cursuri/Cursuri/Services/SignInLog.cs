using System.Collections.Concurrent;

namespace Cursuri.Services;

// Ce a văzut platforma la ultima autentificare a fiecărui utilizator, de la pornirea aplicației.
// Este doar o copie, pentru afișare: sursa autoritară pentru roluri este Keycloak.
public class SignInLog
{
    public record Entry(IReadOnlyList<string> Roles, DateTimeOffset SignedInAt);

    private readonly ConcurrentDictionary<string, Entry> entries = new();

    public void Record(string username, IReadOnlyList<string> roles) =>
        entries[username] = new Entry(roles, DateTimeOffset.Now);

    public Entry? Find(string username) =>
        entries.TryGetValue(username, out var entry) ? entry : null;
}
