using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var urlApi = builder.Configuration["Api:Url"] ?? "http://localhost:5280";
builder.Services.AddHttpClient<IApiVentas, ApiVentas>(c => c.BaseAddress = new Uri(urlApi.TrimEnd('/') + "/"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AgregarSesion(builder.Configuration);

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
app.MapearSesion();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
