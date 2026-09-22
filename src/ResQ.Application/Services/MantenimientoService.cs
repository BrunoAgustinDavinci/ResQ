using Microsoft.EntityFrameworkCore;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

/// <summary>
/// SEG-06: cifra lo que haya quedado guardado en claro. Pasa con los datos
/// semilla (los scripts SQL los insertan sin cifrar, porque la clave solo la
/// conoce la aplicacion) y con lo cargado antes de que un campo se cifrara.
///
/// Se ejecuta al arrancar la aplicacion. Es idempotente: Encrypt y EncryptBytes
/// no vuelven a cifrar lo que ya esta cifrado, asi que correrlo en cada arranque
/// no cambia nada una vez que la base quedo al dia.
/// </summary>
public class MantenimientoService
{
    private const string Redactado = "(dato sensible)";

    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;
    private readonly string _rutaAdjuntos;

    public MantenimientoService(ResQDbContext context, EncryptionService enc, string rutaAdjuntos)
    {
        _context = context;
        _enc = enc;
        _rutaAdjuntos = rutaAdjuntos;
    }

    public async Task CifrarDatosEnClaroAsync()
    {
        foreach (var f in await _context.Formulario.ToListAsync())
        {
            f.NombreSolicitante = _enc.Encrypt(f.NombreSolicitante);
            f.MailSolicitante = _enc.Encrypt(f.MailSolicitante);
            f.TelefonoSolicitante = _enc.Encrypt(f.TelefonoSolicitante);
            f.NombreMenor = _enc.Encrypt(f.NombreMenor);
            f.DNI = _enc.Encrypt(f.DNI);
            f.Calle = _enc.Encrypt(f.Calle);
            f.Altura = _enc.Encrypt(f.Altura);
            f.CodigoPostal = _enc.Encrypt(f.CodigoPostal);
            f.Comentarios = _enc.Encrypt(f.Comentarios);
        }

        foreach (var c in await _context.Comentario.ToListAsync())
            c.Texto = _enc.Encrypt(c.Texto);

        foreach (var t in await _context.Turno.Where(t => t.Nota != null).ToListAsync())
            t.Nota = _enc.Encrypt(t.Nota);

        // En el historial no se cifra: se redacta, igual que los demas campos
        // sensibles. El historial dice que cambio, no que decia.
        foreach (var d in await _context.HistorialDetalle.Where(d => d.CampoModificado == "Comentarios").ToListAsync())
        {
            if (d.ValorAnterior is not null) d.ValorAnterior = Redactado;
            if (d.ValorNuevo is not null) d.ValorNuevo = Redactado;
        }

        await _context.SaveChangesAsync();

        var adjuntos = new AdjuntoService(_context, _rutaAdjuntos, _enc);
        foreach (var a in await _context.Adjunto.ToListAsync())
        {
            var ruta = adjuntos.RutaFisica(a.Ruta);
            if (ruta is null || !File.Exists(ruta)) continue;

            var contenido = await File.ReadAllBytesAsync(ruta);
            var cifrado = _enc.EncryptBytes(contenido);
            if (!ReferenceEquals(cifrado, contenido)) await File.WriteAllBytesAsync(ruta, cifrado);
        }
    }
}
