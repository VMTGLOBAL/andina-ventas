using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pedidos;

/// El API en memoria con los dobles de los puertos.
public static class ApiEnMemoria
{
    public static HttpClient Con(Doble doble) =>
        new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<IRepositorioClientes>(doble);
                s.AddSingleton<IRepositorioProductos>(doble);
                s.AddSingleton<IReferenciasLegado>(doble);
                s.AddSingleton<IContadorDocumentos>(doble);
                s.AddSingleton<IRepositorioPedidos>(doble);
                s.AddSingleton<IRepositorioEntregas>(doble);
                s.AddSingleton<IRepositorioFacturas>(doble);
                s.AddSingleton<TimeProvider>(new RelojFijo());
            });
        }).CreateClient();
}
