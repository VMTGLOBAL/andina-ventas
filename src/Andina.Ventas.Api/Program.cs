using Andina.Ventas.Api;
using Andina.Ventas.Api.Datos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarDatos();
builder.Services.AgregarErrores();

var app = builder.Build();
await app.MigrarNuevoAsync();
app.UsarErrores();
app.MapearBaseComun();
app.MapearAcceso();
app.MapearPedidos();
app.MapearEntregas();
app.MapearFacturas();
app.Run();
