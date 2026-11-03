-- Pasa la ubicacion de Formulario a columnas de texto (se guarda cifrada) sin perder datos.
-- Idempotente: se puede correr mas de una vez. Los valores viejos se cifran solos al arrancar la app.
IF COL_LENGTH('Formulario', 'Localidad') IS NULL
    ALTER TABLE Formulario ADD Localidad nvarchar(max) NULL;
IF COL_LENGTH('Formulario', 'IdDepartamentoGeoref') IS NULL
    ALTER TABLE Formulario ADD IdDepartamentoGeoref nvarchar(max) NULL;
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Formulario') AND name = 'Latitud' AND system_type_id = 62) -- 62 = float
BEGIN
    ALTER TABLE Formulario ADD LatitudTxt nvarchar(max) NULL, LongitudTxt nvarchar(max) NULL;
    EXEC('UPDATE Formulario SET LatitudTxt = CONVERT(nvarchar(max), Latitud, 3), LongitudTxt = CONVERT(nvarchar(max), Longitud, 3)'); -- estilo 3 = 17 digitos
    ALTER TABLE Formulario DROP COLUMN Latitud, Longitud;
    EXEC sp_rename 'Formulario.LatitudTxt', 'Latitud', 'COLUMN';
    EXEC sp_rename 'Formulario.LongitudTxt', 'Longitud', 'COLUMN';
END
ALTER TABLE Formulario ALTER COLUMN Localidad nvarchar(max) NULL;
ALTER TABLE Formulario ALTER COLUMN IdDepartamentoGeoref nvarchar(max) NULL;
GO
