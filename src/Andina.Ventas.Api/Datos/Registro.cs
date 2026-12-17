using System.Collections.Concurrent;
using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

/// Conecta los puertos del Dominio con sus adaptadores.
public static class Registro
{
    static readonly ConcurrentDictionary<string, ServerVersion> Versiones = new();

    // Solo se recuerda la versión cuando se pudo detectar.
    static ServerVersion Version(string cadena) => Versiones.GetOrAdd(cadena, ServerVersion.AutoDetect);

    static string Cadena(IServiceProvider servicios, string nombre) =>
        servicios.GetRequiredService<IConfiguration>().GetConnectionString(nombre)
        ?? throw new InvalidOperationException($"Falta ConnectionStrings:{nombre}");

    public static IServiceCollection AgregarDatos(this IServiceCollection servicios)
    {
        servicios.AddScoped(s =>
        {
            var cadena = Cadena(s, "Legado");
            var opciones = new DbContextOptionsBuilder<LegadoContext>().UseMySql(cadena, Version(cadena)).Options;
            return new LegadoContext(opciones, s.GetRequiredService<IConfiguration>()["Legado:Prefijo"] ?? "0_");
        });
        servicios.AddDbContext<NuevoContext>((s, o) =>
        {
            var cadena = Cadena(s, "Nuevo");
            o.UseMySql(cadena, Version(cadena));
        });

        servicios.AddScoped<IRepositorioClientes, RepositorioClientes>();
        servicios.AddScoped<IRepositorioProductos, RepositorioProductos>();
        servicios.AddScoped<IRepositorioListas, RepositorioListas>();
        servicios.AddScoped<IReferenciasLegado, ReferenciasLegado>();
        servicios.AddScoped<IPreferenciasLegado, PreferenciasLegado>();
        servicios.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
        servicios.AddScoped<IRepositorioClaves, RepositorioClaves>();
        servicios.AddSingleton<IHasherClaves, HasherClaves>();
        servicios.AddScoped<ServicioAcceso>();
        servicios.AddScoped<IContadorDocumentos, ContadorDocumentos>();
        servicios.AddScoped<ServicioNumeracion>();
        servicios.AddScoped<IRepositorioPedidos, RepositorioPedidos>();
        servicios.AddScoped<ServicioPedidos>();
        servicios.AddScoped<IRepositorioEntregas, RepositorioEntregas>();
        servicios.AddScoped<ServicioEntregas>();
        servicios.AddScoped<IRepositorioFacturas, RepositorioFacturas>();
        servicios.AddScoped<ServicioFacturas>();
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddSingleton<IComprobadorBases, ComprobadorBases>();
        return servicios;
    }

    /// Crea o actualiza andina_nuevo al arrancar. Si la base no responde, el API arranca igual y /api/salud lo dice.
    public static async Task MigrarNuevoAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Nuevo:Migrar", true)) return;
        try
        {
            using var ambito = app.Services.CreateScope();
            await ambito.ServiceProvider.GetRequiredService<NuevoContext>().Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "No se pudo migrar andina_nuevo");
        }
    }
}
