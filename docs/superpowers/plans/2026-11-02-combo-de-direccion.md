# Combo de dirección con Georef (DIR-01) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Que la calle de un caso se elija de una lista que se va filtrando mientras se escribe (como AFIP), mostrando localidad y partido, y que el mapa del detalle y de la edición muestre el punto con la dirección escrita en vez de coordenadas.

**Architecture:** Un servicio nuevo (`GeorefService`) consulta la API oficial Georef (apis.datos.gob.ar) para sugerir calles de toda la provincia de Buenos Aires (San Miguel primero) y para ubicar `calle + altura` dentro del partido elegido. `GeocodificacionController` lo expone a la web. Un componente JS reutilizable (`resqIniciarDireccion`) lo usa en el detalle de la situación y en la edición completa, con un mapa Leaflet. Al guardar queda el punto elegido (no se vuelve a buscar con "San Miguel" forzado).

**Tech Stack:** ASP.NET Core MVC .NET 8, EF Core, Leaflet + OpenStreetMap, API Georef.

**Spec:** conversación del 02/11/2026 (alcance: toda la provincia con San Miguel primero; detalle + edición completa).

## Global Constraints

- Georef: `https://apis.datos.gob.ar/georef/api/` (`calles`, `direcciones`), provincia `06` (Buenos Aires); sin clave. San Miguel = departamento `06760`.
- No usar Nominatim para autocompletar (su política lo prohíbe); sigue siendo el respaldo para una ubicación aproximada.
- Si Georef falla o no responde: no se rompe nada, el campo sigue siendo texto libre y se guarda por texto como hasta ahora.
- Columnas nuevas en `Formulario` (`Localidad`, `IdDepartamentoGeoref`, ambas NULL) → `CreateResQ.sql`.
- Coordenadas elegidas por el usuario son autoritativas: solo se re-geocodifica por texto si la dirección cambió y no vino un punto con partido.
- Commits en español, cortos, sin atribución. No probar en la app: `dotnet build` / `dotnet test`.

---

### Task 1: Georef (servicio y endpoints)
**Files:** Create `Application/Interfaces/IGeorefService.cs`, `Application/Services/GeorefService.cs`, `Application/DTOs/GeorefDtos.cs`; Modify `Web/Controllers/GeocodificacionController.cs`, `Web/Program.cs`, `Application/Services/DireccionGeocodificable.cs`.
**Interfaces:** `Task<List<CalleSugeridaDto>> BuscarCallesAsync(string texto)`; `Task<UbicacionDto?> UbicarAsync(string calle, string altura, string departamentoId)`; `GET /Geocodificacion/Calles?q=`; `GET /Geocodificacion/Ubicar?calle&altura&departamentoId&partido`.
- [ ] Tests con handler HTTP falso y JSON con la forma real de Georef: orden San Miguel primero, mínimo 3 letras, rango de alturas, título en minúsculas legibles, falla de red → lista vacía / null; `Ubicar` exacto → aproximado (Nominatim) → no encontrado.
- [ ] Implementar y commit.

### Task 2: Persistencia
**Files:** Modify `Domain/Entities/Formulario.cs`, `CreateResQ.sql`, `Application/DTOs/FormularioDto.cs`, `Application/Services/FormularioService.cs`, `Application/Services/HistorialService.cs`, `Web/Controllers/HomeController.cs` (`DetalleSituacionRequest`, `GuardarDetalle`), `Web/Models/FormularioCreateViewModel.cs`, `Web/Controllers/FormularioController.cs` (Edit).
- [ ] Tests: crear/actualizar con punto elegido lo guarda tal cual; sin punto o sin partido se geocodifica por texto; sin cambio de dirección no toca el punto; `GuardarDetalle` persiste `Localidad`, partido y coordenadas; rangos inválidos se rechazan.
- [ ] Implementar y commit.

### Task 3: Componente JS y pantallas
**Files:** Modify `Web/Views/Shared/_Layout.cshtml` (componente), `Web/Views/Home/_SituacionDetalle.cshtml`, `Web/Views/Home/Index.cshtml`, `Web/Views/Formulario/Edit.cshtml`.
- [ ] Combo accesible (flechas, Enter, Escape), chip de partido, validación de altura contra el rango, mapa Leaflet con la dirección escrita debajo, punto guardado al abrir, sin marcar "cambios sin guardar" por la búsqueda inicial.
- [ ] `node --check`, build y tests; commit y push.
