using Microsoft.EntityFrameworkCore;

namespace ResQ.Tests;

/// <summary>
/// Red de seguridad para DT-08: el modelo nombra las claves foraneas como
/// IdUsuario / IdFormulario / IdGrupo, mientras que la convencion de EF Core
/// espera UsuarioId / FormularioId / GrupoId. Mientras cada relacion este
/// mapeada explicitamente funciona bien, pero si alguien agrega una entidad
/// nueva y se olvida del mapeo, EF no da error de compilacion: inventa una
/// clave foranea en la sombra y el problema aparece recien en runtime, al
/// consultar contra SQL Server (la columna inventada no existe en la base).
///
/// Estos tests hacen que ese olvido rompa el build de tests en vez de romper
/// la aplicacion en produccion.
/// </summary>
public class ModeloRelacionesTests
{
    [Fact]
    public void Ninguna_clave_foranea_queda_en_la_sombra()
    {
        using var context = TestDbContextFactory.Create();

        var enLaSombra = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetForeignKeys())
            .SelectMany(fk => fk.Properties)
            .Where(p => p.IsShadowProperty())
            .Select(p => $"{((Microsoft.EntityFrameworkCore.Metadata.IEntityType)p.DeclaringType).ClrType.Name}.{p.Name}")
            .Distinct()
            .OrderBy(n => n)
            .ToList();

        Assert.True(enLaSombra.Count == 0,
            "EF Core creo claves foraneas que no existen como propiedad ni como columna en la base: " +
            string.Join(", ", enLaSombra) +
            ". Falta mapear la relacion con HasForeignKey(...) en su IEntityTypeConfiguration.");
    }

    [Fact]
    public void Ninguna_propiedad_del_modelo_queda_en_la_sombra()
    {
        using var context = TestDbContextFactory.Create();

        // Cubre tambien el caso de la columna duplicada (UsuarioId1), que aparece
        // cuando hay dos relaciones hacia la misma entidad y solo una esta mapeada.
        var enLaSombra = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties())
            .Where(p => p.IsShadowProperty())
            .Select(p => $"{((Microsoft.EntityFrameworkCore.Metadata.IEntityType)p.DeclaringType).ClrType.Name}.{p.Name}")
            .OrderBy(n => n)
            .ToList();

        Assert.True(enLaSombra.Count == 0,
            "El modelo tiene propiedades que no existen en las entidades: " +
            string.Join(", ", enLaSombra));
    }

    [Fact]
    public void Las_claves_foraneas_apuntan_a_columnas_que_existen_en_el_script_de_la_base()
    {
        // No alcanza con que EF tenga la propiedad: la columna tiene que existir
        // con ese mismo nombre en CreateResQ.sql, que es como se crea la base real.
        var script = File.ReadAllText(RutaDe("sql/CreateResQ.sql"));

        using var context = TestDbContextFactory.Create();

        var faltantes = new List<string>();
        foreach (var entidad in context.Model.GetEntityTypes())
        {
            var tabla = entidad.GetTableName();
            if (tabla is null) continue;

            foreach (var propiedad in entidad.GetForeignKeys().SelectMany(fk => fk.Properties))
            {
                var columna = propiedad.GetColumnName();
                if (!script.Contains($"[{columna}]", StringComparison.OrdinalIgnoreCase))
                    faltantes.Add($"{tabla}.{columna}");
            }
        }

        Assert.True(faltantes.Count == 0,
            "Hay claves foraneas mapeadas a columnas que no estan en CreateResQ.sql: " +
            string.Join(", ", faltantes.Distinct()));
    }

    private static string RutaDe(string archivo)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, archivo)))
            dir = dir.Parent;

        Assert.True(dir is not null, $"No se encontro {archivo} subiendo desde {AppContext.BaseDirectory}");
        return Path.Combine(dir!.FullName, archivo);
    }
}
