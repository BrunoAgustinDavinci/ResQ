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
    private readonly IGeocodificacionService _geo;

    public FormularioService(ResQDbContext context, EncryptionService enc, IGeocodificacionService geo)
    {
        _context = context;
        _enc = enc;
        _geo = geo;
    }

    /// <summary>
    /// El punto que eligio quien cargo la direccion (con su partido) vale tal cual:
    /// buscarlo de nuevo por texto, con San Miguel forzado, lo movia al lugar equivocado.
    /// Si no hay punto elegido, se busca por texto.
    /// </summary>
    private async Task<(double Lat, double Lng)?> UbicarAsync(FormularioDto dto) =>
        !string.IsNullOrWhiteSpace(dto.IdDepartamentoGeoref) && dto.Latitud is double lat && dto.Longitud is double lng
            ? (lat, lng)
            : await _geo.GeocodificarAsync(DireccionGeocodificable.Armar(dto.Calle, dto.Altura));

    private static string? LimpiarLocalidad(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    // La ubicacion se guarda cifrada: la coordenada va como texto con punto decimal ("R" no
    // pierde digitos) y se vuelve numero al leer. Un valor viejo en claro tambien se lee bien.
    private string? CifrarCoordenada(double? valor) =>
        valor is double v ? _enc.Encrypt(v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)) : null;

    private double? DescifrarCoordenada(string? texto) =>
        double.TryParse(_enc.Decrypt(texto), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
            ? v
            : null;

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

    public async Task<int?> GetIdByCodigoAsync(Guid codigo) =>
        await _context.Formulario.Where(f => f.Codigo == codigo).Select(f => (int?)f.Id).FirstOrDefaultAsync();

    public async Task<List<int>> GetIdsSinActualizarAsync(int idEstado, int diasSinActividad)
    {
        var limite = DateTime.Now.AddDays(-diasSinActividad);
        return await _context.Formulario
            .Where(f => f.IdEstado == idEstado)
            .Where(f => f.Historial.Max(h => h.FechaCambio) < limite)
            .Select(f => f.Id)
            .ToListAsync();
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

        var ultimos = await _context.Historial
            .GroupBy(h => h.IdFormulario)
            .Select(g => new { Id = g.Key, Fecha = g.Max(h => h.FechaCambio) })
            .ToDictionaryAsync(g => g.Id, g => g.Fecha);

        return formularios.Select(f =>
        {
            var dto = MapToDto(f);
            dto.UltimaModificacion = ultimos.TryGetValue(f.Id, out var fecha) && fecha > f.FechaCarga ? fecha : f.FechaCarga;
            return dto;
        });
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

    public async Task<FormularioDto> CreateAsync(FormularioDto formularioDto, int? creadorId = null)
    {
        var coords = await UbicarAsync(formularioDto);

        var formulario = new Formulario
        {
            Latitud = CifrarCoordenada(coords?.Lat),
            Longitud = CifrarCoordenada(coords?.Lng),
            Localidad = _enc.Encrypt(LimpiarLocalidad(formularioDto.Localidad)),
            IdDepartamentoGeoref = _enc.Encrypt(LimpiarLocalidad(formularioDto.IdDepartamentoGeoref)),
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
            Comentarios = _enc.Encrypt(formularioDto.Comentarios),
            // La importacion trae la marca temporal del Google Form; el alta comun no manda fecha.
            FechaCarga = formularioDto.FechaCarga == default ? DateTime.Now : formularioDto.FechaCarga,
            EntidadId = formularioDto.EntidadId,
            IdEstado = formularioDto.IdEstado,
            IdUsuarioResponsable = formularioDto.IdUsuarioResponsable,
            IdPrioridad = formularioDto.IdPrioridad
        };

        _context.Formulario.Add(formulario);
        await _context.SaveChangesAsync();

        // Primera entrada del historial: quien cargo el caso y cuando.
        _context.Historial.Add(new Historial
        {
            IdFormulario = formulario.Id,
            // Un caso sin responsable queda a nombre de quien lo carga.
            IdUsuario = creadorId ?? formulario.IdUsuarioResponsable
                ?? throw new InvalidOperationException("Falta quien carga el caso."),
            FechaCambio = DateTime.Now,
            Comentario = "Alta del caso"
        });
        await _context.SaveChangesAsync();

        return await GetByIdAsync(formulario.Id) ?? formularioDto;
    }

    // Campos que se guardan encriptados (ver CreateAsync/MapToDto). Si un cambio
    // en alguno de estos quedara en HistorialDetalle en texto plano, anularia la
    // proteccion de CRIT-01: cualquiera con acceso al historial vería el DNI o
    // el nombre del menor sin desencriptar nada. HIS-01: se cifra el valor real
    // (recuperable para quien ya tiene acceso al caso) en vez de redactarlo con
    // un texto generico.
    private static readonly string[] _camposSensibles =
    {
        "NombreSolicitante", "MailSolicitante", "TelefonoSolicitante",
        "NombreMenor", "DNI", "Calle", "Altura", "CodigoPostal", "Localidad",
        // Texto libre sobre la familia y el menor (SEG-06).
        "Comentarios"
    };

    public async Task UpdateAsync(FormularioDto formularioDto, int usuarioActualId)
    {
        var formulario = await _context.Formulario.FindAsync(formularioDto.Id);
        if (formulario == null) return;

        var cambios = new List<HistorialDetalle>();

        void Registrar(string campo, string? valorAnterior, string? valorNuevo)
        {
            if (valorAnterior == valorNuevo) return;

            var esSensible = _camposSensibles.Contains(campo);
            cambios.Add(new HistorialDetalle
            {
                CampoModificado = campo,
                ValorAnterior = esSensible ? _enc.Encrypt(valorAnterior) : valorAnterior,
                ValorNuevo = esSensible ? _enc.Encrypt(valorNuevo) : valorNuevo
            });
        }

        Registrar("NombreSolicitante", _enc.Decrypt(formulario.NombreSolicitante), formularioDto.NombreSolicitante);
        Registrar("MailSolicitante", _enc.Decrypt(formulario.MailSolicitante), formularioDto.MailSolicitante);
        Registrar("TelefonoSolicitante", _enc.Decrypt(formulario.TelefonoSolicitante), formularioDto.TelefonoSolicitante);
        Registrar("NombreMenor", _enc.Decrypt(formulario.NombreMenor), formularioDto.NombreMenor);
        Registrar("DNI", _enc.Decrypt(formulario.DNI), formularioDto.DNI);
        Registrar("FechaNacimiento", formulario.FechaNacimiento?.ToString("dd/MM/yyyy"), formularioDto.FechaNacimiento?.ToString("dd/MM/yyyy"));
        Registrar("Calle", _enc.Decrypt(formulario.Calle), formularioDto.Calle);
        Registrar("Altura", _enc.Decrypt(formulario.Altura), formularioDto.Altura);
        Registrar("CodigoPostal", _enc.Decrypt(formulario.CodigoPostal), formularioDto.CodigoPostal);
        var localidad = LimpiarLocalidad(formularioDto.Localidad);
        Registrar("Localidad", _enc.Decrypt(formulario.Localidad), localidad);
        Registrar("Comentarios", _enc.Decrypt(formulario.Comentarios), formularioDto.Comentarios);
        Registrar("MesaArticulacion", formulario.MesaArticulacion ? "Sí" : "No", formularioDto.MesaArticulacion ? "Sí" : "No");
        Registrar("EntidadId", formulario.EntidadId.ToString(), formularioDto.EntidadId.ToString());
        Registrar("IdPrioridad", formulario.IdPrioridad.ToString(), formularioDto.IdPrioridad.ToString());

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
        formulario.Comentarios = _enc.Encrypt(formularioDto.Comentarios);
        formulario.MesaArticulacion = formularioDto.MesaArticulacion;
        formulario.EntidadId = formularioDto.EntidadId;
        formulario.IdPrioridad = formularioDto.IdPrioridad;

        // MAPA-01: solo se vuelve a pedir la geocodificacion si cambio la calle o
        // el numero (el codigo postal no interviene en la busqueda); no tiene sentido pegarle a Nominatim en cada guardado.
        formulario.Localidad = _enc.Encrypt(localidad);
        formulario.IdDepartamentoGeoref = _enc.Encrypt(LimpiarLocalidad(formularioDto.IdDepartamentoGeoref));

        if (cambios.Any(c => c.CampoModificado is "Calle" or "Altura" or "Localidad"))
        {
            var coords = await UbicarAsync(formularioDto);
            formulario.Latitud = CifrarCoordenada(coords?.Lat);
            formulario.Longitud = CifrarCoordenada(coords?.Lng);
        }

        await _context.SaveChangesAsync();

        if (cambios.Count > 0)
        {
            var historial = new Historial
            {
                IdFormulario = formulario.Id,
                IdUsuario = usuarioActualId,
                FechaCambio = DateTime.Now,
                Comentario = "Edición del formulario"
            };
            _context.Historial.Add(historial);
            await _context.SaveChangesAsync();

            foreach (var detalle in cambios)
                detalle.IdHistorial = historial.Id;
            _context.HistorialDetalle.AddRange(cambios);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Borra el caso con todo lo que cuelga de el. La base no tiene borrado en cascada, asi que
    /// se quita cada tabla hija a mano. Los archivos adjuntos en disco los borra quien llama (AdjuntoService).
    /// </summary>
    public async Task DeleteAsync(int id)
    {
        var formulario = await _context.Formulario.FindAsync(id);
        if (formulario == null) return;

        var historiales = await _context.Historial.Where(h => h.IdFormulario == id).ToListAsync();
        var idsHistorial = historiales.Select(h => h.Id).ToList();
        _context.HistorialDetalle.RemoveRange(await _context.HistorialDetalle.Where(d => idsHistorial.Contains(d.IdHistorial)).ToListAsync());
        _context.Historial.RemoveRange(historiales);
        _context.Adjunto.RemoveRange(await _context.Adjunto.Where(a => a.IdFormulario == id).ToListAsync());
        _context.Comentario.RemoveRange(await _context.Comentario.Where(c => c.IdFormulario == id).ToListAsync());
        _context.Turno.RemoveRange(await _context.Turno.Where(t => t.IdFormulario == id).ToListAsync());
        _context.FormularioCriterio.RemoveRange(await _context.FormularioCriterio.Where(fc => fc.IdFormulario == id).ToListAsync());

        // El pedido externo del que salio queda como estaba, solo pierde el vinculo con el caso borrado.
        foreach (var externo in await _context.FormularioExterno.Where(e => e.IdFormularioCreado == id).ToListAsync())
            externo.IdFormularioCreado = null;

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

    public async Task AsignarResponsableAsync(int id, int? usuarioId, int usuarioActualId)
    {
        var formulario = await _context.Formulario.FindAsync(id);
        if (formulario == null) return;

        var responsableAnterior = formulario.IdUsuarioResponsable;
        if (responsableAnterior == usuarioId) return; // sin cambios, no generar historial vacio

        formulario.IdUsuarioResponsable = usuarioId;
        await _context.SaveChangesAsync();

        var historial = new Historial
        {
            IdFormulario = id,
            IdUsuario = usuarioActualId,
            FechaCambio = DateTime.Now,
            Comentario = "Reasignación de responsable"
        };
        _context.Historial.Add(historial);
        await _context.SaveChangesAsync();

        _context.HistorialDetalle.Add(new HistorialDetalle
        {
            IdHistorial = historial.Id,
            CampoModificado = "IdUsuarioResponsable",
            ValorAnterior = responsableAnterior?.ToString(),
            ValorNuevo = usuarioId?.ToString()
        });
        await _context.SaveChangesAsync();
    }

    public async Task<List<int>> GetCriteriosIdsAsync(int formularioId) =>
        await _context.FormularioCriterio
            .Where(fc => fc.IdFormulario == formularioId)
            .Select(fc => fc.IdCriterio)
            .ToListAsync();

    public async Task ReemplazarCriteriosAsync(int formularioId, IEnumerable<int> criterioIds, int? usuarioActualId = null)
    {
        var anteriores = await _context.FormularioCriterio.Where(fc => fc.IdFormulario == formularioId).ToListAsync();
        var idsAnteriores = anteriores.Select(fc => fc.IdCriterio).ToHashSet();
        _context.FormularioCriterio.RemoveRange(anteriores);

        // Distinct por si el formulario manda un id repetido: la PK de
        // FormularioCriterio es compuesta y un duplicado rompería el insert.
        var idsNuevos = criterioIds.Distinct().ToList();
        var nuevos = idsNuevos
            .Select(id => new FormularioCriterio { IdFormulario = formularioId, IdCriterio = id });

        await _context.FormularioCriterio.AddRangeAsync(nuevos);
        await _context.SaveChangesAsync();

        // Con usuario (edicion) se deja constancia de que criterios se sumaron o quitaron.
        if (usuarioActualId is null) return;
        var agregados = idsNuevos.Where(id => !idsAnteriores.Contains(id)).ToList();
        var quitados = idsAnteriores.Where(id => !idsNuevos.Contains(id)).ToList();
        if (agregados.Count == 0 && quitados.Count == 0) return;

        var nombres = await _context.Criterio
            .Where(c => agregados.Contains(c.Id) || quitados.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Descripcion);

        var historial = new Historial
        {
            IdFormulario = formularioId,
            IdUsuario = usuarioActualId.Value,
            FechaCambio = DateTime.Now,
            Comentario = "Criterios de evaluación modificados"
        };
        _context.Historial.Add(historial);
        await _context.SaveChangesAsync();

        _context.HistorialDetalle.AddRange(
            agregados.Select(id => new HistorialDetalle { IdHistorial = historial.Id, CampoModificado = "Criterio agregado", ValorNuevo = nombres.GetValueOrDefault(id) })
            .Concat(quitados.Select(id => new HistorialDetalle { IdHistorial = historial.Id, CampoModificado = "Criterio quitado", ValorAnterior = nombres.GetValueOrDefault(id) })));
        await _context.SaveChangesAsync();
    }

    private FormularioDto MapToDto(Formulario formulario)
    {
        return new FormularioDto
        {
            Id = formulario.Id,
            Codigo = formulario.Codigo,
            Latitud = DescifrarCoordenada(formulario.Latitud),
            Longitud = DescifrarCoordenada(formulario.Longitud),
            Localidad = _enc.Decrypt(formulario.Localidad),
            IdDepartamentoGeoref = _enc.Decrypt(formulario.IdDepartamentoGeoref),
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
            Comentarios = _enc.Decrypt(formulario.Comentarios),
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
            GruposConProblemas = formulario.FormularioCriterio
                .Where(fc => fc.Criterio != null && !fc.Criterio.EsSinProblemas)
                .Select(fc => fc.Criterio!.IdGrupo)
                .Distinct()
                .ToList(),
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