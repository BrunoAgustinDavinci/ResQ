namespace ResQ.Application.Interfaces;

/// <summary>
/// Códigos de un solo uso que se envían por correo: el segundo factor del login
/// y la verificación de cuenta. Ambos viven en la tabla TokenAutenticacion y se
/// distinguen por TipoToken.
/// </summary>
public interface ITokenAutenticacionService
{
    /// <summary>
    /// Invalida los códigos MFA vigentes del usuario y genera uno nuevo.
    /// Devuelve el código para poder enviarlo por correo.
    /// </summary>
    Task<string> GenerarCodigoMfaAsync(int usuarioId);

    /// <summary>Igual que el MFA pero para verificación de cuenta (vence en 24 h).</summary>
    Task<string> GenerarCodigoVerificacionAsync(int usuarioId);

    /// <summary>
    /// Consume el código si es válido, vigente y del tipo correcto. Devuelve
    /// false sin consumir nada si no lo es. Un código sólo sirve una vez.
    /// </summary>
    Task<bool> ConsumirCodigoMfaAsync(int usuarioId, string codigo);

    /// <summary>SEG-02: codigo para restablecer la contraseña. Vale 1 hora y una sola vez.</summary>
    Task<string> GenerarCodigoRecuperacionAsync(int usuarioId);
    Task<bool> ConsumirCodigoRecuperacionAsync(int usuarioId, string codigo);

    Task<bool> ConsumirCodigoVerificacionAsync(int usuarioId, string codigo);
}
