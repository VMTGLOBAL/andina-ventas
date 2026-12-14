using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Andina.Ventas.Web.Servicios;

/// Lo que la cookie guarda del usuario: lo que respondió POST /api/sesion (specs/acceso.md).
public static class SesionFront
{
    const string ClaimUsuario = "usuario";
    const string ClaimNombre = "nombre";
    const string ClaimRol = "rol";
    const string ClaimMenu = "menu";
    const string ClaimAccion = "accion";

    public static ClaimsPrincipal CrearPrincipal(SesionApi sesion)
    {
        List<Claim> claims =
        [
            new(ClaimUsuario, sesion.Usuario),
            new(ClaimNombre, sesion.Nombre),
            new(ClaimRol, sesion.Rol),
            .. sesion.Menu.Select(opcion => new Claim(ClaimMenu, opcion)),
            .. sesion.Acciones.Select(accion => new Claim(ClaimAccion, accion)),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimNombre, ClaimRol));
    }

    public static string Nombre(this ClaimsPrincipal usuario) => usuario.FindFirst(ClaimNombre)?.Value ?? "";

    // CA-13
    public static IReadOnlyList<string> Menu(this ClaimsPrincipal usuario) =>
        usuario.FindAll(ClaimMenu).Select(c => c.Value).ToList();

    // CA-14
    public static bool Puede(this ClaimsPrincipal usuario, string accion) => usuario.HasClaim(ClaimAccion, accion);
}
