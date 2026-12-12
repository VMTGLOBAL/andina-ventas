using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Usuario que ven las pantallas en bUnit; en la aplicación lo da la cookie.
sealed class EstadoDeAutenticacion : AuthenticationStateProvider
{
    public ClaimsPrincipal Usuario { get; set; } = new();

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(Usuario));
}
