using System.ComponentModel.DataAnnotations;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>
/// Reglas de validacion del lado del servidor para el detalle y el alta.
/// Son la ultima barrera: el navegador puede saltearse la validacion HTML5.
/// </summary>
public class ValidacionDetalleTests
{
    private static DetalleSituacionRequest Valido() => new()
    {
        Id = 1, NombreMenor = "Sofía Gómez", DNI = "45.123.678",
        FechaNacimiento = DateTime.Today.AddYears(-10),
        Altura = "345", CodigoPostal = "1704",
        IdUsuarioResponsable = 1, IdEstado = 1, IdPrioridad = 1
    };

    private static List<string> Errores(object modelo)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
        return resultados.SelectMany(r => r.MemberNames).ToList();
    }

    [Fact]
    public void Un_detalle_completo_es_valido() => Assert.Empty(Errores(Valido()));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void El_DNI_es_obligatorio(string? dni)
    {
        var modelo = Valido();
        modelo.DNI = dni;
        Assert.Contains(nameof(modelo.DNI), Errores(modelo));
    }

    [Fact]
    public void La_fecha_de_nacimiento_es_obligatoria()
    {
        var modelo = Valido();
        modelo.FechaNacimiento = null;
        Assert.Contains(nameof(modelo.FechaNacimiento), Errores(modelo));
    }

    [Fact]
    public void El_estado_y_la_prioridad_son_obligatorios()
    {
        var modelo = Valido();
        modelo.IdEstado = 0;
        modelo.IdPrioridad = 0;
        var errores = Errores(modelo);
        Assert.Contains(nameof(modelo.IdEstado), errores);
        Assert.Contains(nameof(modelo.IdPrioridad), errores);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("45123678901")]
    public void El_DNI_con_formato_invalido_se_rechaza(string dni)
    {
        var modelo = Valido();
        modelo.DNI = dni;
        Assert.Contains(nameof(modelo.DNI), Errores(modelo));
    }

    [Fact]
    public void En_el_alta_el_DNI_y_la_fecha_tambien_son_obligatorios()
    {
        var alta = new FormularioCreateViewModel
        {
            NombreMenor = "Test", Altura = "1", CodigoPostal = "1704",
            NombreSolicitante = "s", MailSolicitante = "s@s.com", TelefonoSolicitante = "011-4444-5555",
            EntidadId = 1, PrioridadId = 1
        };
        var errores = Errores(alta);
        Assert.Contains(nameof(alta.DNI), errores);
        Assert.Contains(nameof(alta.FechaNacimiento), errores);
    }
}
