using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class FormularioService : IFormularioService
{
    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;

    public FormularioService(ResQDbContext context, EncryptionService enc)
    {
        _context = context;
        _enc = enc;
    }

    public async Task<FormularioDto?> GetByIdAsync(int id)
    {
        var formulario = await _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .Include(f => f.Entidad)
            .Include(f => f.FormularioCriterio)
                .ThenInclude(fc => fc.Criterio)
                    .ThenInclude(c => c!.Grupo)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (formulario == null) return null;

        return MapToDto(formulario);
    }

    public async Task<IEnumerable<FormularioDto>> GetAllAsync()
    {
        var formularios = await _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .Include(f => f.Entidad)
            .Include(f => f.FormularioCriterio)
                .ThenInclude(fc => fc.Criterio)
                    .ThenInclude(c => c!.Grupo)
            .ToListAsync();

        return formularios.Select(MapToDto);
    }

    public async Task<IEnumerable<FormularioDto>> GetByEstadoAsync(int idEstado)
    {
        var formularios = await _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .Include(f => f.Entidad)
            .Where(f => f.IdEstado == idEstado)
            .ToListAsync();

        return formularios.Select(MapToDto);
    }

    public async Task<IEnumerable<FormularioDto>> GetByResponsableAsync(int idUsuario)
    {
        var formularios = await _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .Include(f => f.Entidad)
            .Where(f => f.IdUsuarioResponsable == idUsuario)
            .ToListAsync();

        return formularios.Select(MapToDto);
    }

    public async Task<IEnumerable<FormularioDto>> GetByPrioridadAsync(int idPrioridad)
    {
        var formularios = await _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .Include(f => f.Entidad)
            .Where(f => f.IdPrioridad == idPrioridad)
            .ToListAsync();

        return formularios.Select(MapToDto);
    }

    public async Task<FormularioDto> CreateAsync(FormularioDto formularioDto)
    {
        var formulario = new Formulario
        {
            NombreSolicitante = _enc.Encrypt(formularioDto.NombreSolicitante),
            MailSolicitante = _enc.Encrypt(formularioDto.MailSolicitante),
            TelefonoSolicitante = _enc.Encrypt(formularioDto.TelefonoSolicitante),
            NombreMenor = _enc.Encrypt(formularioDto.NombreMenor),
            DNI = _enc.Encrypt(formularioDto.DNI),
            FechaNacimiento = formularioDto.FechaNacimiento,
            Edad = formularioDto.Edad,
            Calle = _enc.Encrypt(formularioDto.Calle),
            Altura = _enc.Encrypt(formularioDto.Altura),
            CodigoPostal = _enc.Encrypt(formularioDto.CodigoPostal),
            MesaArticulacion = formularioDto.MesaArticulacion,
            Comentarios = formularioDto.Comentarios,
            FechaCarga = DateTime.Now,
            EntidadId = formularioDto.EntidadId,
            IdEstado = formularioDto.IdEstado,
            IdUsuarioResponsable = formularioDto.IdUsuarioResponsable,
            IdPrioridad = formularioDto.IdPrioridad
        };

        _context.Formulario.Add(formulario);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(formulario.Id) ?? formularioDto;
    }

    public async Task UpdateAsync(FormularioDto formularioDto)
    {
        var formulario = await _context.Formulario.FindAsync(formularioDto.Id);
        if (formulario == null) return;

        formulario.NombreSolicitante = _enc.Encrypt(formularioDto.NombreSolicitante);
        formulario.MailSolicitante = _enc.Encrypt(formularioDto.MailSolicitante);
        formulario.TelefonoSolicitante = _enc.Encrypt(formularioDto.TelefonoSolicitante);
        formulario.NombreMenor = _enc.Encrypt(formularioDto.NombreMenor);
        formulario.DNI = _enc.Encrypt(formularioDto.DNI);
        formulario.FechaNacimiento = formularioDto.FechaNacimiento;
        formulario.Edad = formularioDto.Edad;
        formulario.Calle = _enc.Encrypt(formularioDto.Calle);
        formulario.Altura = _enc.Encrypt(formularioDto.Altura);
        formulario.CodigoPostal = _enc.Encrypt(formularioDto.CodigoPostal);
        formulario.Comentarios = formularioDto.Comentarios;
        formulario.MesaArticulacion = formularioDto.MesaArticulacion;
        formulario.EntidadId = formularioDto.EntidadId;
        formulario.IdPrioridad = formularioDto.IdPrioridad;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var formulario = await _context.Formulario.FindAsync(id);
        if (formulario == null) return;

        _context.Formulario.Remove(formulario);
        await _context.SaveChangesAsync();
    }

    public async Task CambiarEstadoAsync(int id, int nuevoEstadoId, int usuarioId, string? comentario = null)
    {
        var formulario = await _context.Formulario.FindAsync(id);
        if (formulario == null) return;

        var estadoAnterior = formulario.IdEstado;
        formulario.IdEstado = nuevoEstadoId;

        // Crear historial
        var historial = new Historial
        {
            IdFormulario = id,
            IdUsuario = usuarioId,
            FechaCambio = DateTime.Now,
            Comentario = comentario ?? "Cambio de estado"
        };

        _context.Historial.Add(historial);
        await _context.SaveChangesAsync();

        // Crear detalle del historial
        var detalle = new HistorialDetalle
        {
            IdHistorial = historial.Id,
            CampoModificado = "IdEstado",
            ValorAnterior = estadoAnterior.ToString(),
            ValorNuevo = nuevoEstadoId.ToString()
        };

        _context.HistorialDetalle.Add(detalle);
        await _context.SaveChangesAsync();
    }

    public async Task AsignarResponsableAsync(int id, int usuarioId)
    {
        var formulario = await _context.Formulario.FindAsync(id);
        if (formulario == null) return;

        formulario.IdUsuarioResponsable = usuarioId;
        await _context.SaveChangesAsync();
    }

    private FormularioDto MapToDto(Formulario formulario)
    {
        return new FormularioDto
        {
            Id = formulario.Id,
            NombreSolicitante = _enc.Decrypt(formulario.NombreSolicitante),
            MailSolicitante = _enc.Decrypt(formulario.MailSolicitante),
            TelefonoSolicitante = _enc.Decrypt(formulario.TelefonoSolicitante),
            NombreMenor = _enc.Decrypt(formulario.NombreMenor),
            DNI = _enc.Decrypt(formulario.DNI),
            FechaNacimiento = formulario.FechaNacimiento,
            Edad = formulario.Edad,
            Calle = _enc.Decrypt(formulario.Calle),
            Altura = _enc.Decrypt(formulario.Altura),
            CodigoPostal = _enc.Decrypt(formulario.CodigoPostal),
            MesaArticulacion = formulario.MesaArticulacion,
            Comentarios = formulario.Comentarios,
            FechaCarga = formulario.FechaCarga,
            EntidadId = formulario.EntidadId,
            NombreEntidad = formulario.Entidad?.Nombre,
            IdEstado = formulario.IdEstado,
            NombreEstado = formulario.Estado?.Nombre,
            IdUsuarioResponsable = formulario.IdUsuarioResponsable,
            NombreResponsable = formulario.UsuarioResponsable != null
                ? $"{formulario.UsuarioResponsable.Nombre} {formulario.UsuarioResponsable.Apellido}"
                : null,
            IdPrioridad = formulario.IdPrioridad,
            NombrePrioridad = formulario.Prioridad?.Nombre,
            TipoGrupo = formulario.FormularioCriterio
                .Select(fc => fc.Criterio?.Grupo?.Nombre)
                .FirstOrDefault(n => n != null) ?? "Sin grupo",
            CriteriosPorGrupo = formulario.FormularioCriterio
                .Where(fc => fc.Criterio != null)
                .GroupBy(fc => fc.Criterio!.Grupo?.Nombre ?? "Sin grupo")
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(fc => fc.Criterio!.Descripcion).ToList()
                )
        };
    }
}