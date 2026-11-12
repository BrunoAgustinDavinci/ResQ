using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using ResQ.Application.DTOs;

namespace ResQ.Web.Servicios;

/// <summary>
/// La identidad que se guarda en la cookie de sesion. Se arma en un solo lugar
/// para el login y para refrescarla cuando alguien cambia sus datos: el nombre
/// del menu sale de esta cookie, asi que si no se rehace, un cambio de perfil no
/// se ve hasta volver a iniciar sesion.
/// </summary>
public static class IdentidadUsuario
{
    private const string ClaimSesion = "resq:sesion";

    // Una sesion por usuario: cada login nuevo cambia la marca y la sesion anterior deja de valer.
    // ponytail: en memoria (hay una sola instancia); si la app se reinicia, las sesiones abiertas
    // siguen valiendo hasta el proximo login. Pasar a una columna en Usuario si eso molesta.
    private static readonly ConcurrentDictionary<int, string> SesionVigente = new();

    public static ClaimsPrincipal Crear(UsuarioDto usuario, bool sesionNueva = false)
    {
        if (sesionNueva) SesionVigente[usuario.Id] = Guid.NewGuid().ToString("N");

        return new(new ClaimsIdentity(new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(ClaimTypes.Email, usuario.Mail),
            new(ClaimTypes.Role, usuario.NombreRol),
            new(ClaimSesion, SesionVigente.GetValueOrDefault(usuario.Id, ""))
        }, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>False si el mismo usuario inicio sesion despues en otro lado.</summary>
    public static bool EsSesionVigente(ClaimsPrincipal principal) =>
        !int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
        || !SesionVigente.TryGetValue(id, out var vigente)
        || vigente == principal.FindFirst(ClaimSesion)?.Value;
}
