using Andina.Ventas.Api;
using Andina.Ventas.Api.Datos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarDatos();
builder.Services.AgregarErrores();
if (!builder.Environment.IsDevelopment()) builder.Services.AddProblemDetails();

var app = builder.Build();
// CA-26: va antes de mirar X-Api-Key.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.ExigirClaveApi();
app.Services.GetRequiredService<Andina.Ventas.Dominio.IHasherClaves>(); // CA-28: sin Claves:Firma no arranca.
await app.MigrarNuevoAsync();
// CA-27: en Development queda la página detallada, que agrega WebApplication.
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler();
app.UsarErrores();
app.MapearBaseComun();
app.MapearAcceso();
app.MapearPedidos();
app.MapearEntregas();
app.MapearFacturas();
app.Run();
