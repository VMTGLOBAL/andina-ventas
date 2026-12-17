using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var urlApi = builder.Configuration["Api:Url"] ?? "http://localhost:5280";
var claveApi = builder.Configuration["Api:Clave"];
builder.Services.AddHttpClient<IApiVentas, ApiVentas>(c =>
    {
        c.BaseAddress = new Uri(urlApi.TrimEnd('/') + "/");
        // CA-18: el API pide la clave en cada llamada (specs/acceso.md).
        if (!string.IsNullOrWhiteSpace(claveApi)) c.DefaultRequestHeaders.Add("X-Api-Key", claveApi);
    })
    .RedactLoggedHeaders(["X-Api-Key"]); // CA-21
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AgregarSesion(builder.Configuration, builder.Environment);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // CA-26
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapearSesion();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
