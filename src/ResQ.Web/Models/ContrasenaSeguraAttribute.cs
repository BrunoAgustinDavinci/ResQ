using System.ComponentModel.DataAnnotations;
using ResQ.Application.Services;

namespace ResQ.Web.Models;

/// <summary>
/// Aplica PoliticaContrasena en el modelo, para que una contraseña floja se
/// rechace antes de gastar el codigo de recuperacion o de crear el usuario.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class ContrasenaSeguraAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        // Required se ocupa del vacio.
        if (value is not string texto || texto.Length == 0) return ValidationResult.Success;

        var error = PoliticaContrasena.Validar(texto);
        return error is null ? ValidationResult.Success : new ValidationResult(error);
    }
}
