using Andina.Ventas.Api;
using Andina.Ventas.Api.Datos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarDatos();
builder.Services.AgregarErrores();
if (!builder.Environment.IsDevelopment()) builder.Services.AddProblemDetails();

var app = builder.Build();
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
