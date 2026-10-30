using ResQ.Application.Services;
using ResQ.Web.Models;

namespace ResQ.Tests.Application;

/// <summary>Reglas de las contraseñas nuevas: largo, repetidos y consecutivos.</summary>
public class PoliticaContrasenaTests
{
    [Theory]
    [InlineData("Marcos7391")]
    [InlineData("Sol.Luna.42")]
    [InlineData("Casa1357Verde")]
    [InlineData("OtraClave456")]      // 3 consecutivos no alcanzan: el limite es 4
    [InlineData("Aabbcc73Zz")]        // repetidos de a dos, no de a tres
    public void Acepta_contrasenas_razonables(string contrasena) =>
        Assert.Null(PoliticaContrasena.Validar(contrasena));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ab3$xy")]            // menos de 8
    [InlineData("1234567")]           // 7
    public void Rechaza_las_demasiado_cortas(string contrasena) =>
        Assert.Contains("al menos 8", PoliticaContrasena.Validar(contrasena));

    [Theory]
    [InlineData("Marcos1111x")]
    [InlineData("aaaPerro73")]
    [InlineData("Perro73!!!x")]
    [InlineData("PerrooOo73x")]       // mayusculas y minusculas cuentan como iguales
    public void Rechaza_tres_o_mas_caracteres_iguales_seguidos(string contrasena) =>
        Assert.Contains("iguales seguidos", PoliticaContrasena.Validar(contrasena));

    [Theory]
    [InlineData("Marcos1234x")]
    [InlineData("Marcos4321x")]
    [InlineData("abcdPerro73")]
    [InlineData("Perro73DCBA")]
    [InlineData("xxMNOPxx73")]        // sin distinguir mayusculas
    public void Rechaza_cuatro_o_mas_caracteres_consecutivos(string contrasena) =>
        Assert.Contains("consecutivos", PoliticaContrasena.Validar(contrasena));

    [Fact]
    public void Los_consecutivos_no_cruzan_de_letras_a_numeros()
    {
        // '9' y ':' no son digitos seguidos; 'z' y '{' tampoco son letras.
        Assert.Null(PoliticaContrasena.Validar("Perro89:;x"));
        Assert.Null(PoliticaContrasena.Validar("Perrxyz{|7"));
    }

    [Fact]
    public async Task El_servicio_rechaza_una_contrasena_floja_aunque_el_modelo_se_saltee()
    {
        using var context = TestDbContextFactory.Create();
        var usuario = new ResQ.Domain.Entities.Usuario
        {
            Nombre = "A", Apellido = "B", Mail = "a@b.com", Contraseña = "x", IdRol = 1
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();

        var (exito, motivo) = await new UsuarioService(context).CambiarContrasenaAsync(usuario.Id, "Clave1234x");

        Assert.False(exito);
        Assert.Contains("consecutivos", motivo);
    }

    [Theory]
    [InlineData(typeof(UsuarioCreateViewModel), nameof(UsuarioCreateViewModel.Contraseña))]
    [InlineData(typeof(RestablecerContrasenaViewModel), nameof(RestablecerContrasenaViewModel.Contrasena))]
    [InlineData(typeof(CambiarContrasenaObligatoriaViewModel), nameof(CambiarContrasenaObligatoriaViewModel.Contrasena))]
    public void Los_formularios_que_eligen_contrasena_aplican_la_politica(Type modelo, string propiedad) =>
        Assert.NotEmpty(modelo.GetProperty(propiedad)!
            .GetCustomAttributes(typeof(ContrasenaSeguraAttribute), inherit: true));
}
