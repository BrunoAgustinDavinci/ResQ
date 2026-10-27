using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Common;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class FormularioExternoService : IFormularioExternoService
{
    public const int LargoMaximoMotivo = 500;

    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;
    private readonly IFormularioService _formularios;
    private readonly INotificacionService _notificaciones;
    private readonly EmailService _email;
    private readonly ILogger<FormularioExternoService> _logger;

    public FormularioExternoService(
        ResQDbContext context, EncryptionService enc, IFormularioService formularios,
        INotificacionService notificaciones, EmailService email, ILogger<FormularioExternoService> logger)
    {
        _context = context;
        _enc = enc;
        _formularios = formularios;
        _notificaciones = notificaciones;
        _email = email;
        _logger = logger;
    }

    public async Task<ResultadoOperacionDto> EnviarAsync(FormularioExternoDto dto)
    {
        // Esto viene de una pagina publica: nada se da por sentado.
        if (!await _context.Entidad.AnyAsync(e => e.Id == dto.EntidadId))
            return ResultadoOperacionDto.Error("La entidad elegida no existe.");

        var criterios = await _context.Criterio
            .Where(c => dto.Criterios.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync();

        var fila = new FormularioExterno
        {
            NombreSolicitante = _enc.Encrypt(dto.NombreSolicitante),
            MailSolicitante = _enc.Encrypt(dto.MailSolicitante),
            TelefonoSolicitante = _enc.Encrypt(dto.TelefonoSolicitante),
            NombreMenor = _enc.Encrypt(dto.NombreMenor),
            DNI = _enc.Encrypt(dto.DNI),
            FechaNacimiento = dto.FechaNacimiento,
            Edad = dto.Edad,
            Calle = _enc.Encrypt(dto.Calle),
            Altura = _enc.Encrypt(dto.Altura),
            CodigoPostal = _enc.Encrypt(dto.CodigoPostal),
            MesaArticulacion = dto.MesaArticulacion,
            Comentarios = _enc.Encrypt(dto.Comentarios),
            EntidadId = dto.EntidadId,
            Estado = FormularioExterno.EstadoPendiente,
            FechaEnvio = DateTime.Now,
            Criterios = criterios.Select(id => new FormularioExternoCriterio { IdCriterio = id }).ToList()
        };

        _context.FormularioExterno.Add(fila);
        await _context.SaveChangesAsync();

        // Quien revisa casos nuevos es supervision y administracion; el aviso
        // por mail sale por la cola de notificaciones (con reintento y segun
        // las preferencias de cada uno).
        var revisores = await _context.Usuario
            .Where(u => u.Rol!.Nombre == RolesSistema.Administrador || u.Rol!.Nombre == RolesSistema.Supervisor)
            .Select(u => u.Id)
            .ToListAsync();

        foreach (var id in revisores)
            await _notificaciones.NotificarAsync(id, null, NotificacionService.TipoCasoExterno,
                "Llegó un caso externo para revisar", "/CasosExternos");

        return ResultadoOperacionDto.Ok();
    }

    public async Task<List<FormularioExternoDto>> GetPendientesAsync()
    {
        var filas = await _context.FormularioExterno
            .Include(f => f.Entidad)
            .Include(f => f.Criterios).ThenInclude(c => c.Criterio)
            .Where(f => f.Estado == FormularioExterno.EstadoPendiente)
            .OrderBy(f => f.FechaEnvio).ThenBy(f => f.Id)
            .ToListAsync();

        return filas.Select(f => new FormularioExternoDto
        {
            Id = f.Id,
            NombreSolicitante = _enc.Decrypt(f.NombreSolicitante),
            MailSolicitante = _enc.Decrypt(f.MailSolicitante),
            TelefonoSolicitante = _enc.Decrypt(f.TelefonoSolicitante),
            NombreMenor = _enc.Decrypt(f.NombreMenor),
            DNI = _enc.Decrypt(f.DNI),
            FechaNacimiento = f.FechaNacimiento,
            Edad = f.Edad,
            Calle = _enc.Decrypt(f.Calle),
            Altura = _enc.Decrypt(f.Altura),
            CodigoPostal = _enc.Decrypt(f.CodigoPostal),
            MesaArticulacion = f.MesaArticulacion,
            Comentarios = _enc.Decrypt(f.Comentarios),
            EntidadId = f.EntidadId,
            NombreEntidad = f.Entidad?.Nombre,
            FechaEnvio = f.FechaEnvio,
            Estado = f.Estado,
            MotivoRechazo = f.MotivoRechazo,
            Criterios = f.Criterios.Select(c => c.IdCriterio).ToList(),
            CriteriosTexto = f.Criterios.Select(c => c.Criterio?.Descripcion ?? string.Empty).ToList()
        }).ToList();
    }

    public async Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId)
    {
        var fila = await _context.FormularioExterno.Include(f => f.Criterios).FirstOrDefaultAsync(f => f.Id == id);
        if (fila is null) return ResultadoOperacionDto.Error("El caso no existe.");
        if (fila.Estado != FormularioExterno.EstadoPendiente) return ResultadoOperacionDto.Error("Este caso ya fue revisado.");

        var estadoInicial = await _context.Estado.FirstOrDefaultAsync(e => e.EsInicial);
        if (estadoInicial is null) return ResultadoOperacionDto.Error("No hay un estado inicial configurado.");

        // Caso sin triar todavia: arranca como el mas urgente para no perderlo de
        // vista, y se corrige al toque desde el detalle si no corresponde.
        var prioridad = await _context.Prioridad.OrderBy(p => p.Orden).ThenBy(p => p.Id).FirstOrDefaultAsync();
        if (prioridad is null) return ResultadoOperacionDto.Error("No hay prioridades configuradas.");

        var creado = await _formularios.CreateAsync(new FormularioDto
        {
            NombreSolicitante = _enc.Decrypt(fila.NombreSolicitante),
            MailSolicitante = _enc.Decrypt(fila.MailSolicitante),
            TelefonoSolicitante = _enc.Decrypt(fila.TelefonoSolicitante),
            NombreMenor = _enc.Decrypt(fila.NombreMenor),
            DNI = _enc.Decrypt(fila.DNI),
            FechaNacimiento = fila.FechaNacimiento,
            Edad = fila.Edad,
            Calle = _enc.Decrypt(fila.Calle),
            Altura = _enc.Decrypt(fila.Altura),
            CodigoPostal = _enc.Decrypt(fila.CodigoPostal),
            Comentarios = _enc.Decrypt(fila.Comentarios),
            MesaArticulacion = fila.MesaArticulacion,
            EntidadId = fila.EntidadId,
            IdEstado = estadoInicial.Id,
            IdPrioridad = prioridad.Id,
            IdUsuarioResponsable = usuarioId,
            FechaCarga = fila.FechaEnvio
        });

        if (fila.Criterios.Count > 0)
            await _formularios.ReemplazarCriteriosAsync(creado.Id, fila.Criterios.Select(c => c.IdCriterio));

        fila.Estado = FormularioExterno.EstadoAceptado;
        fila.FechaRevision = DateTime.Now;
        fila.IdUsuarioRevisor = usuarioId;
        fila.IdFormularioCreado = creado.Id;
        await _context.SaveChangesAsync();

        await AvisarAlSolicitanteAsync(fila, "Tu pedido fue aceptado — ResQ",
            "Recibimos tu pedido y fue aceptado: el equipo de la DDA va a tomar el caso.");

        return new ResultadoOperacionDto { Exito = true, IdFormulario = creado.Id };
    }

    public async Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo)
    {
        motivo = (motivo ?? string.Empty).Trim();
        if (motivo.Length == 0) return ResultadoOperacionDto.Error("Indicá el motivo del rechazo.");
        if (motivo.Length > LargoMaximoMotivo)
            return ResultadoOperacionDto.Error($"El motivo no puede superar los {LargoMaximoMotivo} caracteres.");

        var fila = await _context.FormularioExterno.FindAsync(id);
        if (fila is null) return ResultadoOperacionDto.Error("El caso no existe.");
        if (fila.Estado != FormularioExterno.EstadoPendiente) return ResultadoOperacionDto.Error("Este caso ya fue revisado.");

        fila.Estado = FormularioExterno.EstadoRechazado;
        fila.MotivoRechazo = motivo;
        fila.FechaRevision = DateTime.Now;
        fila.IdUsuarioRevisor = usuarioId;
        await _context.SaveChangesAsync();

        await AvisarAlSolicitanteAsync(fila, "Tu pedido no pudo ser aceptado — ResQ",
            $"No pudimos dar curso a tu pedido. Motivo: {WebUtility.HtmlEncode(motivo)}");

        return ResultadoOperacionDto.Ok();
    }

    /// <summary>
    /// Si el mail falla se loguea y listo: la decision ya esta tomada y no se
    /// revierte. El mail no nombra al menor ni repite datos del caso.
    /// </summary>
    private async Task AvisarAlSolicitanteAsync(FormularioExterno fila, string asunto, string mensajeHtml)
    {
        try
        {
            var nombre = WebUtility.HtmlEncode(_enc.Decrypt(fila.NombreSolicitante));
            var cuerpo = $@"
            <div style='font-family:Inter,sans-serif;max-width:480px;margin:0 auto;padding:32px;'>
                <h2 style='color:#091426;'>ResQ — DDA San Miguel</h2>
                <p>Hola <strong>{nombre}</strong>,</p>
                <p>{mensajeHtml}</p>
            </div>";

            await _email.EnviarAsync(_enc.Decrypt(fila.MailSolicitante), asunto, cuerpo);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo avisar al solicitante del caso externo {Id}", fila.Id);
        }
    }
}
