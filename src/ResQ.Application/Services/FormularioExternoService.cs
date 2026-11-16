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
        var error = await GuardarAsync(dto, FormularioExterno.OrigenFormularioExterno);
        if (error is not null) return error;

        await AvisarARevisoresAsync("Llegó un caso externo para revisar", actorId: null);
        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> ImportarAsync(List<FormularioExternoDto> casos, int usuarioId)
    {
        // Un DNI que ya es un caso, que ya espera en la bandeja o que se repite dentro del
        // mismo archivo no se vuelve a cargar: importar dos veces el mismo Excel no duplica nada.
        // El DNI está cifrado (IV al azar), así que se compara descifrado.
        var vistos = new HashSet<string>();
        foreach (var f in await _formularios.GetAllAsync())
            if (SoloDigitos(f.DNI) is { Length: > 0 } d) vistos.Add(d);
        foreach (var f in await _context.FormularioExterno.Where(f => f.Estado == FormularioExterno.EstadoPendiente).ToListAsync())
            if (SoloDigitos(_enc.Decrypt(f.DNI)) is { Length: > 0 } d) vistos.Add(d);

        var resultado = ResultadoOperacionDto.Ok();
        var cargados = 0;
        for (var i = 0; i < casos.Count; i++)
        {
            var dni = SoloDigitos(casos[i].DNI);
            if (dni.Length > 0 && !vistos.Add(dni))
            {
                resultado.IndicesOmitidos.Add(i);
                continue;
            }

            var error = await GuardarAsync(casos[i], FormularioExterno.OrigenImportacion);
            if (error is not null) return error;
            cargados++;
        }

        if (cargados > 0)
            await AvisarARevisoresAsync(
                cargados == 1 ? "Se cargó 1 caso importado para revisar" : $"Se cargaron {cargados} casos importados para revisar",
                actorId: usuarioId);

        return resultado;
    }

    /// <summary>Cifra y guarda un pedido pendiente. Devuelve el error, o null si se guardo.</summary>
    private async Task<ResultadoOperacionDto?> GuardarAsync(FormularioExternoDto dto, string origen)
    {
        // Esto puede venir de una pagina publica: nada se da por sentado.
        if (!await _context.Entidad.AnyAsync(e => e.Id == dto.EntidadId))
            return ResultadoOperacionDto.Error("La entidad elegida no existe.");

        var criterios = await _context.Criterio
            .Where(c => dto.Criterios.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync();

        _context.FormularioExterno.Add(new FormularioExterno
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
            Origen = origen,
            Avisos = dto.Avisos.Count > 0 ? _enc.Encrypt(string.Join("\n", dto.Avisos)) : null,
            Estado = FormularioExterno.EstadoPendiente,
            FechaEnvio = dto.FechaEnvio == default ? DateTime.Now : dto.FechaEnvio,
            Criterios = criterios.Select(id => new FormularioExternoCriterio { IdCriterio = id }).ToList()
        });
        await _context.SaveChangesAsync();
        return null;
    }

    /// <summary>
    /// Quien revisa casos nuevos es supervision; el aviso por
    /// mail sale por la cola de notificaciones (con reintento y segun las
    /// preferencias de cada uno).
    /// </summary>
    private async Task AvisarARevisoresAsync(string texto, int? actorId)
    {
        var revisores = await _context.Usuario
            .Where(u => u.Activo && (u.Rol!.Nombre == RolesSistema.Supervisor))
            .Select(u => u.Id)
            .ToListAsync();

        foreach (var id in revisores)
            await _notificaciones.NotificarAsync(id, actorId, NotificacionService.TipoCasoExterno, texto, "/CasosExternos");
    }

    public Task<int> ContarPendientesAsync() =>
        _context.FormularioExterno.CountAsync(f => f.Estado == FormularioExterno.EstadoPendiente);

    public async Task<List<FormularioExternoDto>> GetPendientesAsync()
    {
        var filas = await _context.FormularioExterno
            .Include(f => f.Entidad)
            .Include(f => f.Criterios).ThenInclude(c => c.Criterio)
            .Where(f => f.Estado == FormularioExterno.EstadoPendiente)
            .OrderBy(f => f.FechaEnvio).ThenBy(f => f.Id)
            .ToListAsync();

        // El DNI esta cifrado (con IV al azar): no se puede buscar por SQL, se
        // compara contra los casos ya descifrados. Se calcula al mostrar y no se
        // guarda, asi no queda desactualizado.
        var casosPorDni = new Dictionary<string, int>();
        foreach (var f in await _formularios.GetAllAsync())
        {
            var digitos = SoloDigitos(f.DNI);
            if (digitos.Length > 0) casosPorDni.TryAdd(digitos, f.Id);
        }

        var dnis = filas.Select(f => SoloDigitos(_enc.Decrypt(f.DNI))).ToList();

        return filas.Select((f, i) => new FormularioExternoDto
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
            Origen = f.Origen,
            Avisos = string.IsNullOrEmpty(f.Avisos)
                ? new List<string>()
                : _enc.Decrypt(f.Avisos).Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList(),
            DniExistente = dnis[i].Length > 0 && casosPorDni.TryGetValue(dnis[i], out var idCaso) ? idCaso : null,
            DniRepetidoEnBandeja = dnis[i].Length > 0 && dnis.Where((d, j) => j != i && d == dnis[i]).Any(),
            Estado = f.Estado,
            MotivoRechazo = f.MotivoRechazo,
            Criterios = f.Criterios.Select(c => c.IdCriterio).ToList(),
            CriteriosTexto = f.Criterios.Select(c => c.Criterio?.Descripcion ?? string.Empty).ToList()
        }).ToList();
    }

    private static string SoloDigitos(string? texto) => new((texto ?? string.Empty).Where(char.IsDigit).ToArray());

    public async Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId, int prioridadId, int responsableId)
    {
        var fila = await _context.FormularioExterno.Include(f => f.Criterios).FirstOrDefaultAsync(f => f.Id == id);
        if (fila is null) return ResultadoOperacionDto.Error("El caso no existe.");
        if (fila.Estado != FormularioExterno.EstadoPendiente) return ResultadoOperacionDto.Error("Este caso ya fue revisado.");

        if (!await _context.Prioridad.AnyAsync(p => p.Id == prioridadId))
            return ResultadoOperacionDto.Error("Seleccionar una prioridad.");
        // 0 = "Sin asignación": el caso queda sin responsable.
        int? asignado = responsableId > 0 ? responsableId : null;
        if (asignado is not null && !await _context.Usuario.AnyAsync(u => u.Id == asignado && u.Activo))
            return ResultadoOperacionDto.Error("Seleccionar un responsable.");

        var estadoInicial = await _context.Estado.FirstOrDefaultAsync(e => e.EsInicial);
        if (estadoInicial is null) return ResultadoOperacionDto.Error("No hay un estado inicial configurado.");

        // Con responsable desde el alta, el caso nace "En progreso" (no "Sin asignación").
        var estadoAlta = estadoInicial;
        if (asignado is not null)
            estadoAlta = await _context.Estado
                .Where(e => !e.EsInicial && !e.EsFinal && e.Orden > estadoInicial.Orden)
                .OrderBy(e => e.Orden)
                .FirstOrDefaultAsync() ?? estadoInicial;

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
            IdEstado = estadoAlta.Id,
            IdPrioridad = prioridadId,
            IdUsuarioResponsable = asignado,
            FechaCarga = fila.FechaEnvio
        }, usuarioId);

        if (fila.Criterios.Count > 0)
            await _formularios.ReemplazarCriteriosAsync(creado.Id, fila.Criterios.Select(c => c.IdCriterio));

        fila.Estado = FormularioExterno.EstadoAceptado;
        fila.FechaRevision = DateTime.Now;
        fila.IdUsuarioRevisor = usuarioId;
        fila.IdFormularioCreado = creado.Id;
        await _context.SaveChangesAsync();

        await AvisarAlSolicitanteAsync(fila, "El caso fue tomado por la Dirección de Articulación de San Miguel",
            "El caso fue tomado por la Dirección de Articulación de San Miguel.", devuelto: false);

        return new ResultadoOperacionDto { Exito = true, IdFormulario = creado.Id };
    }

    public async Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo)
    {
        motivo = (motivo ?? string.Empty).Trim();
        if (motivo.Length == 0) return ResultadoOperacionDto.Error("Indicar el motivo de la devolución.");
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

        await AvisarAlSolicitanteAsync(fila, "El caso fue devuelto — Dirección de Articulación de San Miguel",
            $"Motivo: {WebUtility.HtmlEncode(motivo)}", devuelto: true);

        return ResultadoOperacionDto.Ok();
    }

    /// <summary>
    /// Si el mail falla se loguea y listo: la decision ya esta tomada y no se
    /// revierte. El mail no nombra al menor ni repite datos del caso.
    /// </summary>
    private async Task AvisarAlSolicitanteAsync(FormularioExterno fila, string asunto, string mensajeHtml, bool devuelto)
    {
        try
        {
            await _email.EnviarCasoAsync(_enc.Decrypt(fila.MailSolicitante), asunto, mensajeHtml, devuelto);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo avisar al solicitante del caso externo {Id}", fila.Id);
        }
    }
}
