namespace ResQ.Application.Services;

/// <summary>
/// Reglas de las contraseñas nuevas (son datos sensibles de menores): minimo 8
/// caracteres, sin caracteres repetidos seguidos ("1111", "aaa") y sin tramos
/// consecutivos ("1234", "4321", "abcd"). Se aplica al elegirla, no a las que
/// ya existen.
/// </summary>
public static class PoliticaContrasena
{
    public const int LargoMinimo = 8;

    /// <summary>Cuantos caracteres iguales seguidos ya cuentan como repetido.</summary>
    public const int RepetidosMaximos = 3;

    /// <summary>Cuantos caracteres seguidos en orden ya cuentan como consecutivos.</summary>
    public const int ConsecutivosMaximos = 4;

    /// <summary>Devuelve el motivo si no cumple, o null si es valida.</summary>
    public static string? Validar(string? contrasena)
    {
        var c = contrasena?.Trim() ?? string.Empty;

        if (c.Length < LargoMinimo)
            return $"La contraseña tiene que tener al menos {LargoMinimo} caracteres.";

        if (TieneTramo(c, RepetidosMaximos, paso: 0))
            return $"La contraseña no puede tener {RepetidosMaximos} o más caracteres iguales seguidos (por ejemplo 1111 o aaa).";

        if (TieneTramo(c, ConsecutivosMaximos, paso: 1) || TieneTramo(c, ConsecutivosMaximos, paso: -1))
            return $"La contraseña no puede tener {ConsecutivosMaximos} o más caracteres consecutivos (por ejemplo 1234 o abcd).";

        return null;
    }

    /// <summary>
    /// Hay un tramo de <paramref name="largo"/> caracteres donde cada uno es el
    /// anterior mas <paramref name="paso"/> (0 = iguales, 1 = ascendente, -1 =
    /// descendente). Letras sin distinguir mayusculas; los consecutivos solo
    /// cuentan entre letras o entre numeros.
    /// </summary>
    private static bool TieneTramo(string c, int largo, int paso)
    {
        var minusculas = c.ToLowerInvariant();

        for (var i = 0; i + largo <= minusculas.Length; i++)
        {
            var tramo = true;
            for (var j = 1; j < largo && tramo; j++)
            {
                var anterior = minusculas[i + j - 1];
                var actual = minusculas[i + j];
                tramo = actual - anterior == paso
                        && (paso == 0 || (char.IsDigit(anterior) && char.IsDigit(actual))
                                      || (char.IsLetter(anterior) && char.IsLetter(actual)));
            }

            if (tramo) return true;
        }

        return false;
    }
}
