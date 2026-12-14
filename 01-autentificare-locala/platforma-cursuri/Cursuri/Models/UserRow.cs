using Cursuri.Services;

namespace Cursuri.Models;

// Un rând din pagina Users: contul, ce spune registrul secretariatului despre el și ce roluri a adus
// ultimul token Keycloak (null dacă utilizatorul nu s-a autentificat de la pornirea aplicației).
public record UserRow(IdentityRecord Account, string SecretariatCheck, SignInLog.Entry? LastSignIn);
