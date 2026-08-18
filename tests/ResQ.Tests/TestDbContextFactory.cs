using Microsoft.EntityFrameworkCore;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests;

/// <summary>
/// Crea un ResQDbContext respaldado por el proveedor InMemory de EF Core, aislado
/// por test (nombre de base unico por instancia). Sirve para probar los Services
/// sin depender de una instancia real de SQL Server.
/// </summary>
internal static class TestDbContextFactory
{
    public static ResQDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ResQDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ResQDbContext(options);
    }
}
