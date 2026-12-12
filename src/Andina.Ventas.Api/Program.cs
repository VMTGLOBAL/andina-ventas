using Andina.Ventas.Api;
using Andina.Ventas.Api.Datos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarDatos();

var app = builder.Build();
await app.MigrarNuevoAsync();
app.MapearBaseComun();
app.Run();
