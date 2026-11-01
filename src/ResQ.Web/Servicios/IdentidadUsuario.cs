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
    public static ClaimsPrincipal Crear(UsuarioDto usuario) => new(new ClaimsIdentity(new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
        new(ClaimTypes.Name, usuario.NombreCompleto),
        new(ClaimTypes.Email, usuario.Mail),
        new(ClaimTypes.Role, usuario.NombreRol)
    }, CookieAuthenticationDefaults.AuthenticationScheme));
}
