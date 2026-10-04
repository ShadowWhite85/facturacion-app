using System.Security.Claims;

namespace Facturacion.Api.Controllers;

public static class UsuarioActual
{
    /// <summary>Email del usuario autenticado, para auditoría ("sistema" si no hay sesión, ej. en tests).</summary>
    public static string Email(ClaimsPrincipal? usuario) =>
        usuario?.FindFirstValue(ClaimTypes.Email)
        ?? usuario?.FindFirstValue("email")
        ?? "sistema";
}
