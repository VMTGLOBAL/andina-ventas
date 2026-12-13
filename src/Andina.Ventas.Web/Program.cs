using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpClient<IApiVentas, ApiVentas>(cliente =>
    cliente.BaseAddress = new Uri(builder.Configuration["Api:Url"]!));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(cookie =>
    {
        cookie.Cookie.Name = "andina.sesion";
        cookie.LoginPath = "/entrar"; // CA-10
        cookie.ExpireTimeSpan = TimeSpan.FromMinutes(builder.Configuration.GetValue("Sesion:Minutos", 10));
        cookie.SlidingExpiration = true;
        // CA-16: el plazo vuelve a empezar con cada petición, no solo pasada la mitad.
        cookie.Events.OnCheckSlidingExpiration = contexto =>
        {
            contexto.ShouldRenew = true;
            return Task.CompletedTask;
        };
    });
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<TimeProvider>((cookie, reloj) => cookie.TimeProvider = reloj);
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// CA-15: pedir el formulario obliga a validar el token antifalsificación.
app.MapPost("/salir", async (HttpContext contexto, IFormCollection _) =>
{
    await contexto.SignOutAsync();
    return Results.LocalRedirect("/entrar");
});

app.Run();
