USE ResQ;
GO

-- =============================================
-- NIVEL 0: Tablas maestras (sin dependencias)
-- =============================================

-- Roles del sistema
SET IDENTITY_INSERT Rol ON;
INSERT INTO Rol (Id, Nombre) VALUES 
(1, 'Administrador'),
(2, 'Supervisor'),
(3, 'Operador');
SET IDENTITY_INSERT Rol OFF;

-- Estados de las situaciones
SET IDENTITY_INSERT Estado ON;
INSERT INTO Estado (Id, Nombre, Orden, ColorHex, ColorBootstrap, EsInicial, EsFinal) VALUES
(1, 'Sin Asignación', 1, '#cbd5e1', 'secondary', 1, 0),
(2, 'En Progreso',    2, '#4c8dff', 'primary',   0, 0),
(3, 'Demorado',       3, '#ba1a1a', 'danger',    0, 0),
(4, 'Terminado',      4, '#198754', 'success',   0, 1);
SET IDENTITY_INSERT Estado OFF;

-- Prioridades
SET IDENTITY_INSERT Prioridad ON;
INSERT INTO Prioridad (Id, Nombre, Descripcion, Orden, ColorBootstrap, EsCritica) VALUES
(1, 'Crítico', 'Requiere atención inmediata - Riesgo grave para el menor', 1, 'danger',    1),
(2, 'Alto',    'Situación urgente que requiere intervención rápida',      2, 'warning',   0),
(3, 'Medio',   'Caso que requiere seguimiento regular',                   3, 'info',      0),
(4, 'Bajo',    'Situación de seguimiento preventivo',                     4, 'secondary', 0);
SET IDENTITY_INSERT Prioridad OFF;

-- Entidades (organizaciones que reportan casos)
SET IDENTITY_INSERT Entidad ON;
INSERT INTO Entidad (Id, Nombre, Direccion, Telefono, Mail, EsGenerica) VALUES 
(1, 'Escuela Primaria N° 5', 'Av. San Martín 1250', '011-4523-7890', 'ep5@edu.ar', 0),
(2, 'Escuela Secundaria N° 12', 'Calle Rivadavia 890', '011-4567-1234', 'es12@edu.ar', 0),
(3, 'Hospital Municipal de Moreno', 'Av. Libertador 3400', '011-4589-0000', 'hospital@moreno.gob.ar', 0),
(4, 'Comisaría 1ra de Moreno', 'Calle Brown 567', '011-4523-9999', 'comisaria1@policia.ar', 0),
(5, 'Centro de Salud N° 8', 'Calle Mitre 234', '011-4534-5678', 'cs8@moreno.gob.ar', 0),
(6, 'Juzgado de Familia N° 2', 'Av. Constitución 1890', '011-4598-7777', 'juzgado2@judicial.ar', 0),
(7, 'Desarrollo Social Municipal', 'Av. del Libertador 500', '011-4523-6000', 'dessocial@moreno.gob.ar', 0),
(8, 'Entidad Genérica', NULL, NULL, NULL, 1);
SET IDENTITY_INSERT Entidad OFF;

-- Grupos de evaluación (para los criterios)
SET IDENTITY_INSERT Grupo ON;
INSERT INTO Grupo (Id, Nombre) VALUES 
(1, 'Vulnerabilidad Familiar'),
(2, 'Situación Educativa'),
(3, 'Salud y Desarrollo'),
(4, 'Contexto Social y Comunitario'),
(5, 'Factores de Riesgo');
SET IDENTITY_INSERT Grupo OFF;

-- =============================================
-- NIVEL 1: Dependen de las maestras
-- =============================================

-- Usuarios del sistema (trabajadoras sociales)
SET IDENTITY_INSERT Usuario ON;
-- EmailVerificado=1: son cuentas preexistentes, no tiene sentido bloquearlas
-- retroactivamente con una verificacion que no existia cuando se cargaron.
INSERT INTO Usuario (Id, Nombre, Apellido, Mail, Contraseña, FechaDeIngreso, IdRol, EmailVerificado) VALUES
(1, 'Laura', 'Fernández', 'lfernandez@resq.org', '123', '2025-01-15 08:00:00', 1, 1),
(2, 'María', 'González', 'mgonzalez@resq.org', '123r', '2025-02-01 08:00:00', 2, 1),
(3, 'Juan', 'Pérez', 'jperez@resq.org', '123', '2025-02-15 08:00:00', 3, 1),
(4, 'Ana', 'López', 'alopez@resq.org', '123', '2025-03-01 08:00:00', 3, 1),
(5, 'Carlos', 'Martínez', 'cmartinez@resq.org', '123', '2025-03-10 08:00:00', 3, 1),
(6, 'Admin', 'Admin', 'admin@resq.org', '123', '2025-03-10 08:00:00', 1, 1);
SET IDENTITY_INSERT Usuario OFF;

-- Criterios de evaluación por grupo
SET IDENTITY_INSERT Criterio ON;

-- Grupo 1: Vulnerabilidad Familiar
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES 
(1, 1, 'Menor con indicios de negligencia en el cuidado básico'),
(2, 1, 'Situación de violencia doméstica en el hogar'),
(3, 1, 'Familia monoparental con dificultades económicas severas'),
(4, 1, 'Pérdida reciente de figura parental o cuidador principal'),
(5, 1, 'Hacinamiento crítico en la vivienda'),
(6, 1, 'Ausencia de adulto responsable en horarios escolares'),
(7, 1, 'Consumo problemático de sustancias en el núcleo familiar'),
(8, 1, 'Antecedentes de intervención de servicios de protección');

-- Grupo 2: Situación Educativa
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES 
(9, 2, 'Ausentismo escolar reiterado sin justificación'),
(10, 2, 'Riesgo de abandono escolar'),
(11, 2, 'Dificultades de aprendizaje sin seguimiento'),
(12, 2, 'Problemas de conducta graves en el ámbito escolar'),
(13, 2, 'Falta de materiales escolares básicos'),
(14, 2, 'Menor que no asiste a institución educativa'),
(15, 2, 'Repitencia recurrente'),
(16, 2, 'Dificultades de integración social en la escuela');

-- Grupo 3: Salud y Desarrollo
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES 
(17, 3, 'Desnutrición o malnutrición evidente'),
(18, 3, 'Ausencia de controles médicos regulares'),
(19, 3, 'Falta de vacunación obligatoria'),
(20, 3, 'Indicadores de maltrato físico'),
(21, 3, 'Problemas de salud mental sin tratamiento'),
(22, 3, 'Discapacidad sin certificado ni tratamiento'),
(23, 3, 'Higiene personal deficiente de forma recurrente'),
(24, 3, 'Retraso en el desarrollo evolutivo');

-- Grupo 4: Contexto Social y Comunitario
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES 
(25, 4, 'Vivienda en zona de alta vulnerabilidad social'),
(26, 4, 'Aislamiento social de la familia'),
(27, 4, 'Falta de acceso a servicios básicos (agua, luz, gas)'),
(28, 4, 'Situación de calle o vivienda precaria'),
(29, 4, 'Menor expuesto a situaciones de violencia barrial'),
(30, 4, 'Familia sin red de apoyo familiar o comunitaria'),
(31, 4, 'Dificultad de acceso a servicios de salud'),
(32, 4, 'Discriminación por origen, género o identidad');

-- Grupo 5: Factores de Riesgo
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES 
(33, 5, 'Menor en situación de calle parcial o total'),
(34, 5, 'Explotación laboral infantil'),
(35, 5, 'Indicios de abuso sexual'),
(36, 5, 'Exposición a consumo de sustancias'),
(37, 5, 'Conductas autolesivas o ideación suicida'),
(38, 5, 'Vinculación con grupos de riesgo delictivo'),
(39, 5, 'Embarazo adolescente sin seguimiento'),
(40, 5, 'Trata de personas o situación de explotación');

SET IDENTITY_INSERT Criterio OFF;

PRINT 'Maestros de ResQ cargados: roles, estados, prioridades, entidades, grupos, criterios y usuarios';
PRINT 'Siguiente paso: INSERT_CASOS.sql';
