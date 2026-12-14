using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Cursuri.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<ICourseCatalog, InMemoryCourseCatalog>();
builder.Services.AddSingleton<IPlatformRegistry, InMemoryPlatformRegistry>();
builder.Services.AddSingleton<ISecretariatRegistry, InMemorySecretariatRegistry>();
builder.Services.AddSingleton<SignInLog>();

// Platforma nu mai verifică parole: autentificarea o face Keycloak (OpenID Connect, authorization code + PKCE),
// iar platforma păstrează doar sesiunea ei, într-un cookie.
var keycloak = builder.Configuration.GetSection("Keycloak");
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        // Nume propriu: un cookie .AspNetCore.Cookies rămas din versiunea cu parole nu mai este acceptat.
        options.Cookie.Name = "cursuri.session";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    })
    .AddOpenIdConnect(options =>
    {
        options.Authority = keycloak["Authority"];
        options.ClientId = keycloak["ClientId"];
        // Secretul vine din user-secrets (Keycloak:ClientSecret) și nu ajunge niciodată într-un fișier versionat.
        options.ClientSecret = keycloak["ClientSecret"]
            ?? throw new InvalidOperationException(
                "Lipsește Keycloak:ClientSecret. Rulează în folderul Cursuri: dotnet user-secrets set \"Keycloak:ClientSecret\" \"<secret>\"");
        // Keycloak rulează în laborator pe http; în producție metadatele ar veni obligatoriu prin https.
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();

        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.SaveTokens = true;                       // id_token-ul trebuie păstrat pentru logout (id_token_hint)
        options.MapInboundClaims = false;                // păstrăm numele claim-urilor din Keycloak
        options.GetClaimsFromUserInfoEndpoint = false;   // ID token-ul are deja roles și student_id

        // Aceleași claim-uri ca în cerința 3 (mapper-ele din cursuri-dedicated).
        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.RoleClaimType = "roles";

        options.Events.OnTokenValidated = AccountMapping.OnTokenValidated;
    });

var app = builder.Build();

// Log-ul cererilor: vede fiecare cerere la intrare și răspunsul ei la ieșire.
app.Use(async (context, next) =>
{
    var watch = System.Diagnostics.Stopwatch.StartNew();
    await next(context);
    Console.WriteLine(
        $"{context.Request.Method} {context.Request.Path} -> {context.Response.StatusCode} ({watch.ElapsedMilliseconds} ms)");
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
