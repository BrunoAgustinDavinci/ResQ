using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

/// <summary>
/// Reglas de formato de los datos de un caso. Las usan el alta/edicion completa
/// (FormularioCreateViewModel) y el guardado desde el modal de detalle
/// (DetalleSituacionRequest), para que un dato que una pantalla rechaza no
/// pueda entrar por la otra.
/// </summary>
public static class ReglasFormulario
{
    // DNI: 8 digitos, con o sin puntos (12.345.678 / 12345678). Son menores: no hay DNI de 7.
    public const string Dni = @"^\d{2}\.?\d{3}\.?\d{3}$";
    public const string DniMensaje = "El DNI debe tener 8 dígitos (con o sin puntos).";

    // Codigo postal: el viejo de 4 digitos (1744) o el CPA (B1744ABC).
    public const string CodigoPostal = @"^([A-Za-z]\d{4}[A-Za-z]{3}|\d{4})$";
    public const string CodigoPostalMensaje = "Código postal inválido: 4 dígitos (1744) o CPA (B1744ABC).";

    // Altura: numero de hasta 5 cifras, o S/N para domicilios sin numeracion.
    public const string Altura = @"^(\d{1,5}|[Ss]/?[Nn])$";
    public const string AlturaMensaje = "El número de calle debe ser numérico (o S/N).";

    public const string Telefono = @"^[\d\s\-\+\(\)]{6,20}$";
    public const string TelefonoMensaje = "Teléfono inválido: solo números, espacios, guiones, + y paréntesis.";

    public const int EdadMaxima = 18;
}

/// <summary>
/// La fecha de nacimiento no puede ser futura ni corresponder a un mayor de
/// edad: ResQ gestiona situaciones de menores. Del lado del cliente la misma
/// regla va como min/max del input date.
/// </summary>
public class FechaNacimientoMenorAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not DateTime fecha) return ValidationResult.Success;

        if (fecha.Date > DateTime.Today)
            return new ValidationResult("La fecha de nacimiento no puede ser futura.");

        if (fecha.Date <= DateTime.Today.AddYears(-(ReglasFormulario.EdadMaxima + 1)))
            return new ValidationResult($"La persona debe ser menor de {ReglasFormulario.EdadMaxima + 1} años.");

        return ValidationResult.Success;
    }
}
