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
INSERT INTO Estado (Id, Nombre) VALUES 
(1, 'Sin Asignación'),
(2, 'En Progreso'),
(3, 'Demorado'),
(4, 'Terminado');
SET IDENTITY_INSERT Estado OFF;

-- Prioridades
SET IDENTITY_INSERT Prioridad ON;
INSERT INTO Prioridad (Id, Nombre, Descripcion) VALUES 
(1, 'Crítico', 'Requiere atención inmediata - Riesgo grave para el menor'),
(2, 'Alto', 'Situación urgente que requiere intervención rápida'),
(3, 'Medio', 'Caso que requiere seguimiento regular'),
(4, 'Bajo', 'Situación de seguimiento preventivo');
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
(5, 'Carlos', 'Martínez', 'cmartinez@resq.org', '123', '2025-03-10 08:00:00', 3, 1);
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

-- =============================================
-- NIVEL 2: Formularios (casos reales de ejemplo)
-- =============================================

SET IDENTITY_INSERT Formulario ON;

-- Caso 1: Alta prioridad - Sin asignar
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    1, 'Carlos Gómez', 'cgomez@gmail.com', '011-6734-2210',
    'Sofía Gómez', '45123678', '2015-07-22', 10,
    'Rivadavia', '345', '1704',
    'Escuela Primaria N° 5', 'Educativa', 'Av. San Martín 1250', '011-4523-7890', 'ep5@edu.ar',
    'Mesa Zonal Oeste', 'Niña con ausentismo reiterado. Docente detectó signos de negligencia en cuidados básicos.',
    '2026-03-15 09:30:00',
    1, 1, 1, 2
);

-- Caso 2: Crítico - Sin asignar
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    2, 'Dra. Mónica Ruiz', 'mruiz@hospital.ar', '011-4589-0000',
    'Mateo Fernández', '46234567', '2016-03-10', 9,
    'San Martín', '1520', '1708',
    'Hospital Municipal de Moreno', 'Salud', 'Av. Libertador 3400', '011-4589-0000', 'hospital@moreno.gob.ar',
    NULL, 'Menor ingresado por desnutrición severa. Familia en situación de calle.',
    '2026-03-18 14:20:00',
    3, 1, 1, 1
);

-- Caso 3: Media - Sin asignar  
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    3, 'Prof. Roberto Sánchez', 'rsanchez@es12.ar', '011-4567-1234',
    'Valentina Morales', '44567890', '2012-11-05', 13,
    'Moreno', '890', '1744',
    'Escuela Secundaria N° 12', 'Educativa', 'Calle Rivadavia 890', '011-4567-1234', 'es12@edu.ar',
    'Mesa Zonal Norte', 'Adolescente con problemática de conducta. Antecedentes de violencia familiar.',
    '2026-03-19 10:15:00',
    2, 1, 2, 3
);

-- Caso 4: Alto - En progreso
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    4, 'Lic. Patricia Rojas', 'projas@dessocial.ar', '011-4523-6000',
    'Lucas Ramírez', '45890123', '2014-05-18', 11,
    'Brown', '456', '1702',
    'Desarrollo Social Municipal', 'Social', 'Av. del Libertador 500', '011-4523-6000', 'dessocial@moreno.gob.ar',
    'Mesa Central', 'Familia derivada por situación de violencia de género. Seguimiento en curso.',
    '2026-03-10 11:00:00',
    7, 2, 2, 2
);

-- Caso 5: Medio - En progreso
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    5, 'Dra. Ana Silva', 'asilva@cs8.ar', '011-4534-5678',
    'Camila Torres', '46123456', '2017-08-22', 8,
    'Mitre', '789', '1706',
    'Centro de Salud N° 8', 'Salud', 'Calle Mitre 234', '011-4534-5678', 'cs8@moreno.gob.ar',
    NULL, 'Menor sin controles de salud. Falta de vacunación.',
    '2026-03-12 15:45:00',
    5, 2, 3, 3
);

-- Caso 6: Alto - Demorado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    6, 'Of. Comisario López', 'clopez@policia.ar', '011-4523-9999',
    'Thiago Benítez', '45678901', '2013-01-30', 13,
    'Sarmiento', '234', '1710',
    'Comisaría 1ra de Moreno', 'Policial', 'Calle Brown 567', '011-4523-9999', 'comisaria1@policia.ar',
    'Mesa Zonal Sur', 'Menor encontrado en situación de calle. Pendiente contacto con familiares.',
    '2026-03-05 16:30:00',
    4, 3, 3, 2
);

-- Caso 7: Medio - Demorado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    7, 'Juez Martín Díaz', 'mdiaz@judicial.ar', '011-4598-7777',
    'Abril Castillo', '44234567', '2011-09-12', 14,
    'Belgrano', '567', '1712',
    'Juzgado de Familia N° 2', 'Judicial', 'Av. Constitución 1890', '011-4598-7777', 'juzgado2@judicial.ar',
    'Mesa Central', 'Caso derivado por juzgado. Aguarda informe técnico.',
    '2026-02-28 09:00:00',
    6, 3, 4, 3
);

-- Caso 8: Bajo - Terminado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    NombreEntidad, Identidad, DireccionEntidad, TelefonoEntidad, MailEntidad,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    8, 'Prof. Andrea Paz', 'apaz@ep5.ar', '011-4523-7890',
    'Nicolás Vargas', '46345678', '2016-04-15', 9,
    'Libertad', '123', '1704',
    'Escuela Primaria N° 5', 'Educativa', 'Av. San Martín 1250', '011-4523-7890', 'ep5@edu.ar',
    NULL, 'Seguimiento preventivo. Caso cerrado exitosamente tras articulación familiar.',
    '2026-02-20 10:30:00',
    1, 4, 2, 4
);

SET IDENTITY_INSERT Formulario OFF;

-- =============================================
-- NIVEL 3: Relaciones FormularioCriterio
-- =============================================

-- Caso 1: Sofía Gómez
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(1, 1),  -- Negligencia en cuidado básico
(1, 9);  -- Ausentismo escolar

-- Caso 2: Mateo Fernández  
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(2, 17), -- Desnutrición
(2, 28); -- Situación de calle

-- Caso 3: Valentina Morales
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(3, 2),  -- Violencia doméstica
(3, 12); -- Problemas de conducta

-- Caso 4: Lucas Ramírez
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(4, 2),  -- Violencia doméstica
(4, 8);  -- Antecedentes de intervención

-- Caso 5: Camila Torres
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(5, 18), -- Ausencia de controles médicos
(5, 19); -- Falta de vacunación

-- Caso 6: Thiago Benítez
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(6, 33), -- Menor en situación de calle
(6, 29); -- Exposición a violencia barrial

-- Caso 7: Abril Castillo
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(7, 8),  -- Antecedentes de intervención
(7, 11); -- Dificultades de aprendizaje

-- Caso 8: Nicolás Vargas (caso cerrado)
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES 
(8, 3),  -- Familia monoparental
(8, 26); -- Aislamiento social

-- =============================================
-- Historial de algunos casos
-- =============================================

SET IDENTITY_INSERT Historial ON;

-- Historial Caso 4 (En progreso)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(1, 4, 2, '2026-03-10 11:30:00', 'Caso asignado para evaluación inicial'),
(2, 4, 2, '2026-03-11 14:00:00', 'Primera visita domiciliaria realizada. Se constató situación de riesgo.');

-- Historial Caso 5 (En progreso)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(3, 5, 3, '2026-03-12 16:00:00', 'Caso asignado'),
(4, 5, 3, '2026-03-14 10:30:00', 'Articulación con centro de salud para recuperar esquema de vacunación');

-- Historial Caso 6 (Demorado)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(5, 6, 3, '2026-03-05 17:00:00', 'Caso recibido desde comisaría'),
(6, 6, 3, '2026-03-08 11:00:00', 'No se logra contacto con referentes familiares. Pendiente gestión de alojamiento transitorio.');

-- Historial Caso 8 (Terminado)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(7, 8, 2, '2026-02-20 11:00:00', 'Inicio de seguimiento'),
(8, 8, 2, '2026-03-01 15:00:00', 'Familia responde positivamente. Articulación con programas sociales efectiva.'),
(9, 8, 2, '2026-03-15 10:00:00', 'Cierre de caso. Familia vinculada con red de apoyo comunitaria.');

SET IDENTITY_INSERT Historial OFF;

-- =============================================
-- Detalles del historial
-- =============================================

SET IDENTITY_INSERT HistorialDetalle ON;

INSERT INTO HistorialDetalle (Id, IdHistorial, CampoModificado, ValorAnterior, ValorNuevo) VALUES 
(1, 1, 'IdEstado', 'Sin Asignación', 'En Progreso'),
(2, 1, 'IdUsuarioResponsable', NULL, 'María González'),
(3, 3, 'IdEstado', 'Sin Asignación', 'En Progreso'),
(4, 5, 'IdEstado', 'Sin Asignación', 'Demorado'),
(5, 9, 'IdEstado', 'En Progreso', 'Terminado');

SET IDENTITY_INSERT HistorialDetalle OFF;

PRINT '✅ Base de datos poblada exitosamente con datos reales de ResQ';
PRINT '📊 Resumen:';
PRINT '   - 3 Roles';
PRINT '   - 4 Estados';
PRINT '   - 4 Prioridades';
PRINT '   - 8 Entidades';
PRINT '   - 5 Grupos de evaluación';
PRINT '   - 40 Criterios de evaluación';
PRINT '   - 5 Usuarios (trabajadoras sociales)';
PRINT '   - 8 Formularios (casos)';
PRINT '   - Historiales y relaciones asociadas';
GO