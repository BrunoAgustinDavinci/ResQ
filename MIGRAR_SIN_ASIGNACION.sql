USE ResQ;
GO

-- =============================================
-- "Sin asignación" deja de ser un estado: pasa a ser la columna de los casos sin
-- responsable (se arma sola). Este script migra una base que ya tenga el estado.
--  * Los casos que estaban en ese estado pasan a "En Progreso" (conservan su responsable, o ninguno).
--  * "En Progreso" pasa a ser el estado inicial (el de los casos nuevos).
--  * Se borra el estado y se acomodan los ordenes.
-- Se puede correr mas de una vez: si el estado ya no existe, no hace nada.
-- =============================================
SET NOCOUNT ON;

DECLARE @sin INT = (SELECT TOP 1 Id FROM dbo.Estado WHERE Nombre = N'Sin Asignación');

IF @sin IS NULL
BEGIN
    PRINT 'No existe el estado "Sin Asignación": nada para migrar.';
    RETURN;
END

DECLARE @orden INT = (SELECT Orden FROM dbo.Estado WHERE Id = @sin);
DECLARE @destino INT = (SELECT TOP 1 Id FROM dbo.Estado WHERE Id <> @sin AND EsFinal = 0 ORDER BY Orden, Id);

IF @destino IS NULL
BEGIN
    PRINT 'No hay otro estado no final al que pasar los casos: no se hizo nada.';
    RETURN;
END

BEGIN TRANSACTION;

UPDATE dbo.Formulario SET IdEstado = @destino WHERE IdEstado = @sin;

-- Cualquier transicion automatica que apuntara al estado que se borra se desactiva.
UPDATE dbo.Estado
SET IdEstadoDestinoAutoTransicion = NULL, DiasParaAutoTransicion = NULL
WHERE IdEstadoDestinoAutoTransicion = @sin;

-- El historial guarda los estados por id: lo que decia "Sin Asignación" pasa a "En Progreso".
UPDATE dbo.HistorialDetalle SET ValorAnterior = CAST(@destino AS NVARCHAR(20))
WHERE CampoModificado = 'IdEstado' AND ValorAnterior = CAST(@sin AS NVARCHAR(20));
UPDATE dbo.HistorialDetalle SET ValorNuevo = CAST(@destino AS NVARCHAR(20))
WHERE CampoModificado = 'IdEstado' AND ValorNuevo = CAST(@sin AS NVARCHAR(20));

UPDATE dbo.Estado SET EsInicial = 0 WHERE Id = @sin;
UPDATE dbo.Estado SET EsInicial = 1 WHERE Id = @destino;

DELETE FROM dbo.Estado WHERE Id = @sin;
UPDATE dbo.Estado SET Orden = Orden - 1 WHERE Orden > @orden;

COMMIT TRANSACTION;

PRINT 'Listo: "Sin Asignación" ya no es un estado.';
GO
