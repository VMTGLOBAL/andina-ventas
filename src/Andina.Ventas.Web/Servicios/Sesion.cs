using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Andina.Ventas.Web.Servicios;

/// Lo que la cookie guarda del usuario y cómo se pregunta por ello.
public static class Sesion
{
    const string NombreCompletoTipo = "nombre";
    const string OpcionTipo = "menu";
    const string AccionTipo = "accion";

    // CA-11: la cookie lleva usuario, nombre, rol, menú y acciones.
    public static ClaimsPrincipal Principal(SesionUsuario sesion) => new(new ClaimsIdentity(
        [
            new(ClaimTypes.Name, sesion.Usuario),
            new(NombreCompletoTipo, sesion.Nombre),
            new(ClaimTypes.Role, sesion.Rol),
            .. sesion.Menu.Select(opcion => new Claim(OpcionTipo, opcion)),
            .. sesion.Acciones.Select(accion => new Claim(AccionTipo, accion)),
        ],
        CookieAuthenticationDefaults.AuthenticationScheme));

    public static string NombreCompleto(this ClaimsPrincipal usuario) => usuario.FindFirst(NombreCompletoTipo)?.Value ?? "";

    public static bool Ve(this ClaimsPrincipal usuario, string opcion) => usuario.HasClaim(OpcionTipo, opcion);

    public static bool Puede(this ClaimsPrincipal usuario, string accion) => usuario.HasClaim(AccionTipo, accion);
}
