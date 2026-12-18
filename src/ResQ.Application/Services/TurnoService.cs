using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class TurnoService : ITurnoService
{
    /// <summary>Tipos de turno que acepta el sistema. El alta valida contra esta lista.</summary>
    public static readonly string[] Tipos = { "Médico", "Psicológico", "Asistencia social", "Otro" };

    /// <summary>Estados de seguimiento de un turno.</summary>
    public static readonly string[] Estados = { "Pendiente", "Cumplido", "Ausente", "Cancelado" };

    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;

    public TurnoService(ResQDbContext context, EncryptionService enc)
    {
        _context = context;
        _enc = enc;
    }

    public async Task<List<TurnoDto>> GetPorFormularioAsync(int formularioId)
    {
        var turnos = await _context.Turno
            .Include(t => t.Usuario)
            .Where(t => t.IdFormulario == formularioId)
            .OrderBy(t => t.FechaHora)
            .ToListAsync();

        return turnos.Select(MapToDto).ToList();
    }


    public async Task<ResultadoOperacionDto> GuardarAsync(TurnoDto dto, int usuarioId)
    {
        if (!Tipos.Contains(dto.Tipo))
            return ResultadoOperacionDto.Error("Seleccionar un tipo de turno válido.");

        if (!Estados.Contains(dto.Estado))
            return ResultadoOperacionDto.Error("Estado de turno inválido.");

        if (dto.FechaHora == default)
            return ResultadoOperacionDto.Error("La fecha y hora del turno son obligatorias.");

        if (dto.Nota?.Length > 500 || dto.Lugar?.Length > 150)
            return ResultadoOperacionDto.Error("El lugar o la nota son demasiado largos.");

        var turno = dto.Id == 0 ? new Turno() : await _context.Turno.FindAsync(dto.Id);
        if (turno is null) return ResultadoOperacionDto.Error("El turno no existe.");

        if (dto.Id == 0)
        {
            if (!await _context.Formulario.AnyAsync(f => f.Id == dto.IdFormulario))
                return ResultadoOperacionDto.Error("El caso no existe.");

            turno.IdFormulario = dto.IdFormulario;
            turno.IdUsuario = usuarioId;
            _context.Turno.Add(turno);
        }

        var cambios = new List<(string Campo, string? Antes, string? Despues)>();
        var nuevaNota = string.IsNullOrWhiteSpace(dto.Nota) ? null : dto.Nota.Trim();
        var nuevoLugar = string.IsNullOrWhiteSpace(dto.Lugar) ? null : dto.Lugar.Trim();
        if (dto.Id != 0)
        {
            const string formato = "dd/MM/yyyy HH:mm";
            if (turno.Estado != dto.Estado) cambios.Add(("Estado del turno", turno.Estado, dto.Estado));
            if (turno.FechaHora != dto.FechaHora) cambios.Add(("Fecha del turno", turno.FechaHora.ToString(formato), dto.FechaHora.ToString(formato)));
            if (turno.Tipo != dto.Tipo) cambios.Add(("Tipo de turno", turno.Tipo, dto.Tipo));
            if (turno.Lugar != nuevoLugar) cambios.Add(("Lugar del turno", turno.Lugar, nuevoLugar));
            // La nota va cifrada: en el historial solo se deja constancia de que cambio, no su texto.
            if (_enc.Decrypt(turno.Nota) != nuevaNota) cambios.Add(("Nota del turno", null, "(modificada)"));
        }

        // Mover la fecha hacia adelante vuelve a habilitar el recordatorio: si no,
        // un turno reprogramado se quedaria sin aviso.
        if (turno.FechaHora != dto.FechaHora) turno.RecordatorioEnviado = null;

        turno.Tipo = dto.Tipo;
        turno.FechaHora = dto.FechaHora;
        turno.Lugar = nuevoLugar;
        // La nota puede nombrar al menor o describir la situacion: va cifrada (SEG-06).
        turno.Nota = nuevaNota is null ? null : _enc.Encrypt(nuevaNota);
        turno.Estado = dto.Estado;

        await _context.SaveChangesAsync();
        return new ResultadoOperacionDto
        {
            Exito = true,
            IdFormulario = turno.IdFormulario,
            Descripcion = $"{turno.Tipo} — {turno.FechaHora:dd/MM/yyyy HH:mm}",
            Cambios = cambios
        };
    }

    public async Task<ResultadoOperacionDto> EliminarAsync(int turnoId)
    {
        var turno = await _context.Turno.FindAsync(turnoId);
        if (turno is null) return ResultadoOperacionDto.Ok();

        var descripcion = $"{turno.Tipo} — {turno.FechaHora:dd/MM/yyyy HH:mm}";
        var formularioId = turno.IdFormulario;

        _context.Turno.Remove(turno);
        await _context.SaveChangesAsync();

        return new ResultadoOperacionDto { Exito = true, IdFormulario = formularioId, Descripcion = descripcion };
    }

    public async Task<int?> GetFormularioIdAsync(int turnoId) =>
        await _context.Turno.Where(t => t.Id == turnoId).Select(t => (int?)t.IdFormulario).FirstOrDefaultAsync();

    public async Task<List<TurnoDto>> GetPendientesDeRecordatorioAsync(DateTime hasta)
    {
        // La hora se toma aca y viaja como parametro: dentro del Where, EF la
        // traduce a GETDATE(), que en Azure SQL esta en UTC y no en hora argentina.
        var ahora = DateTime.Now;
        var turnos = await _context.Turno
            .Include(t => t.Usuario)
            .Include(t => t.Formulario)
            .Where(t => t.RecordatorioEnviado == null
                        && t.Estado == "Pendiente"
                        && t.FechaHora >= ahora
                        && t.FechaHora <= hasta)
            .OrderBy(t => t.FechaHora)
            .ToListAsync();

        return turnos.Select(MapToDto).ToList();
    }

    public async Task MarcarRecordatorioEnviadoAsync(int turnoId)
    {
        var turno = await _context.Turno.FindAsync(turnoId);
        if (turno is null) return;

        turno.RecordatorioEnviado = DateTime.Now;
        await _context.SaveChangesAsync();
    }

    private TurnoDto MapToDto(Turno t) => new()
    {
        Id = t.Id,
        IdFormulario = t.IdFormulario,
        Tipo = t.Tipo,
        FechaHora = t.FechaHora,
        Lugar = t.Lugar,
        Nota = _enc.Decrypt(t.Nota),
        Estado = t.Estado,
        Autor = t.Usuario is null ? "—" : $"{t.Usuario.Nombre} {t.Usuario.Apellido}",
        // El nombre del menor esta encriptado en Formulario (CRIT-01).
        NombreMenor = t.Formulario is null ? string.Empty : _enc.Decrypt(t.Formulario.NombreMenor) ?? string.Empty,
        IdUsuarioResponsable = t.Formulario?.IdUsuarioResponsable ?? 0
    };
}
