using System.Text.RegularExpressions;
using ResQ.Web.Models;
using Xunit;

namespace ResQ.Tests.Web;

public class ReglasFormularioTests
{
    [Theory]
    [InlineData("45123678", true)]
    [InlineData("45.123.678", true)]
    [InlineData("4512367", false)]      // 7 digitos: ya no
    [InlineData("451236789", false)]
    public void El_dni_tiene_siempre_8_digitos(string dni, bool valido) =>
        Assert.Equal(valido, Regex.IsMatch(dni, ReglasFormulario.Dni));
}
