using Andina.Ventas.Api;
using Andina.Ventas.Api.Datos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarDatos();
// Un cuerpo que no se puede leer se responde igual en todos los entornos (ErroresHttp).
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);

var app = builder.Build();
await app.MigrarNuevoAsync();
app.UsarErroresDelContrato();
app.MapearBaseComun();
app.MapearAcceso();
app.MapearPedidos();
app.MapearEntregas();
app.MapearFacturas();
app.Run();
