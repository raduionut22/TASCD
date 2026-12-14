using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cursuri.Controllers;

public class AccountController(IConfiguration configuration) : Controller
{
    // Nu mai există formular: autentificarea o face Keycloak. Login doar pornește provocarea (challenge).
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        // returnUrl vine de la utilizator: acceptăm doar adrese locale, altfel am face un open redirect.
        var redirectUri = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Home");
        return Challenge(new AuthenticationProperties { RedirectUri = redirectUri },
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [Authorize]
    public IActionResult Me()
    {
        return View(User.Claims);
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    // Identitate validă în Keycloak, dar fără cont pe platformă (vezi AccountMapping).
    [AllowAnonymous]
    public IActionResult NoAccount(string? who)
    {
        var keycloak = configuration.GetSection("Keycloak");
        // Sesiunea Keycloak a rămas deschisă: oferim deconectarea din Keycloak (RP-initiated logout fără id_token_hint,
        // de aceea Keycloak cere o confirmare).
        var signOut = $"{keycloak["Authority"]}/protocol/openid-connect/logout?client_id={Uri.EscapeDataString(keycloak["ClientId"]!)}";
        ViewData["KeycloakLogout"] = signOut;
        ViewData["Who"] = who;
        return View();
    }

    // Ieșirea din ambele scheme: cookie-ul platformei și sesiunea Keycloak (OIDC RP-initiated logout).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        return SignOut(new AuthenticationProperties { RedirectUri = Url.Action("Index", "Home") },
            CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme);
    }
}
