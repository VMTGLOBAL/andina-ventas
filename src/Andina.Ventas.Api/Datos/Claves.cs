using System.Security.Cryptography;
using System.Text;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

/// Fila de clave_usuario, en andina_nuevo: una por usuario del legado (CA-23).
public sealed class FilaClave
{
    public string Usuario { get; set; } = "";
    public string Hash { get; set; } = "";
    public string HuellaLegado { get; set; } = "";
}

public sealed class RepositorioClaves(NuevoContext nuevo, ILogger<RepositorioClaves> log) : IRepositorioClaves
{
    public async Task<ClaveGuardada?> BuscarAsync(string usuario, CancellationToken ct = default) =>
        await nuevo.Claves.AsNoTracking().FirstOrDefaultAsync(c => c.Usuario == usuario, ct) is { } fila
            ? new ClaveGuardada(fila.Hash, fila.HuellaLegado)
            : null;

    // Si dos primeros logins llegan a la vez, la llave primaria deja pasar uno solo.
    public async Task GuardarAsync(string usuario, ClaveGuardada clave, CancellationToken ct = default)
    {
        try
        {
            var fila = await nuevo.Claves.FindAsync([usuario], ct)
                ?? nuevo.Claves.Add(new FilaClave { Usuario = usuario }).Entity;
            fila.Hash = clave.Hash;
            fila.HuellaLegado = clave.HuellaLegado;
            await nuevo.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "No se pudo guardar el hash de la clave; se reintenta en el siguiente login");
            throw;
        }
    }
}

/// PBKDF2 con sal, con el PasswordHasher de ASP.NET Core Identity.
public sealed class HasherClaves(IConfiguration configuracion) : IHasherClaves
{
    static readonly PasswordHasher<object> Identity = new();
    static readonly object Nadie = new();

    // CA-28
    readonly byte[] _firma = configuracion["Claves:Firma"] is { } valor && valor.Trim().Length >= 32
        ? Encoding.UTF8.GetBytes(valor)
        : throw new InvalidOperationException(
            "Falta la configuración Claves:Firma, de 32 caracteres o más (variable de entorno Claves__Firma). El API no arranca sin ella.");

    public string Firmar(string valor) => Convert.ToHexString(HMACSHA256.HashData(_firma, Encoding.UTF8.GetBytes(valor)));

    public string Hashear(string valor) => Identity.HashPassword(Nadie, valor);

    public bool Verifica(string hash, string valor) =>
        Identity.VerifyHashedPassword(Nadie, hash, valor) != PasswordVerificationResult.Failed;
}