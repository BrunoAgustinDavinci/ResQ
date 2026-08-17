namespace ResQ.Domain.Common;

/// <summary>
/// Nombres de los roles tal como estan guardados en la tabla Rol.
///
/// Existen como constantes para que el nombre no quede repetido como string
/// suelto en atributos [Authorize] y en las vistas: un valor que no coincide
/// con la base no produce ningun error de compilacion ni en tiempo de
/// ejecucion, simplemente niega el acceso a todo el mundo en silencio.
/// </summary>
public static class RolesSistema
{
    public const string Administrador = "Administrador";
    public const string Supervisor = "Supervisor";
    public const string Operador = "Operador";
}
