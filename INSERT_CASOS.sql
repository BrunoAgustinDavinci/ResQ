USE ResQ;
GO

-- =============================================
-- ResQ - Casos de vulnerabilidad de ejemplo
-- Correr DESPUES de CreateResQ.sql y INSERT_RESQ.sql:
-- los casos dependen de entidades, usuarios y criterios.
-- =============================================
-- =============================================
-- NIVEL 2: Formularios (casos reales de ejemplo)
-- =============================================

SET IDENTITY_INSERT Formulario ON;

-- Caso 1: Alta prioridad - Sin asignar
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    1, 'Carlos Gómez', 'cgomez@gmail.com', '011-6734-2210',
    'Sofía Gómez', '45123678', '2015-07-22', 10,
    'Rivadavia', '345', '1704',
    'Mesa Zonal Oeste', 'Niña con ausentismo reiterado. Docente detectó signos de negligencia en cuidados básicos.',
    '2026-03-15 09:30:00',
    1, 1, 1, 2
);

-- Caso 2: Crítico - Sin asignar
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    2, 'Dra. Mónica Ruiz', 'mruiz@hospital.ar', '011-4589-0000',
    'Mateo Fernández', '46234567', '2016-03-10', 9,
    'San Martín', '1520', '1708',
    NULL, 'Menor ingresado por desnutrición severa. Familia en situación de calle.',
    '2026-03-18 14:20:00',
    3, 1, 1, 1
);

-- Caso 3: Media - Sin asignar  
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    3, 'Prof. Roberto Sánchez', 'rsanchez@es12.ar', '011-4567-1234',
    'Valentina Morales', '44567890', '2012-11-05', 13,
    'Moreno', '890', '1744',
    'Mesa Zonal Norte', 'Adolescente con problemática de conducta. Antecedentes de violencia familiar.',
    '2026-03-19 10:15:00',
    2, 1, 2, 3
);

-- Caso 4: Alto - En progreso
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    4, 'Lic. Patricia Rojas', 'projas@dessocial.ar', '011-4523-6000',
    'Lucas Ramírez', '45890123', '2014-05-18', 11,
    'Brown', '456', '1702',
    'Mesa Central', 'Familia derivada por situación de violencia de género. Seguimiento en curso.',
    '2026-03-10 11:00:00',
    7, 2, 2, 2
);

-- Caso 5: Medio - En progreso
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    5, 'Dra. Ana Silva', 'asilva@cs8.ar', '011-4534-5678',
    'Camila Torres', '46123456', '2017-08-22', 8,
    'Mitre', '789', '1706',
    NULL, 'Menor sin controles de salud. Falta de vacunación.',
    '2026-03-12 15:45:00',
    5, 2, 3, 3
);

-- Caso 6: Alto - Demorado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    6, 'Of. Comisario López', 'clopez@policia.ar', '011-4523-9999',
    'Thiago Benítez', '45678901', '2013-01-30', 13,
    'Sarmiento', '234', '1710',
    'Mesa Zonal Sur', 'Menor encontrado en situación de calle. Pendiente contacto con familiares.',
    '2026-03-05 16:30:00',
    4, 3, 3, 2
);

-- Caso 7: Medio - Demorado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    7, 'Juez Martín Díaz', 'mdiaz@judicial.ar', '011-4598-7777',
    'Abril Castillo', '44234567', '2011-09-12', 14,
    'Belgrano', '567', '1712',
    'Mesa Central', 'Caso derivado por juzgado. Aguarda informe técnico.',
    '2026-02-28 09:00:00',
    6, 3, 4, 3
);

-- Caso 8: Bajo - Terminado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES (
    8, 'Prof. Andrea Paz', 'apaz@ep5.ar', '011-4523-7890',
    'Nicolás Vargas', '46345678', '2016-04-15', 9,
    'Libertad', '123', '1704',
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


-- =============================================
-- 35 casos adicionales de ejemplo (Id 9 a 43)
-- Repartidos entre los 4 estados y las 4 prioridades, con fechas de carga
-- distribuidas a lo largo de un ano para que Reportes por mes tenga datos.
-- =============================================

SET IDENTITY_INSERT Formulario ON;

INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad
) VALUES
(
    9, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Lautaro Sosa', '49220312', '2011-11-04', 14,
    'Independencia', '3792', '1746',
    'Mesa Zonal Norte', 'Se recibe denuncia por violencia en el grupo conviviente.',
    '2025-09-05 15:15:00',
    4, 4, 4, 3
),
(
    10, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Julian Barrios', '46469389', '2010-07-07', 15,
    'Colombia', '4333', '1708',
    'Mesa Zonal Oeste', 'Derivacion desde programa de acompanamiento familiar.',
    '2025-09-14 08:15:00',
    7, 1, 3, 3
),
(
    11, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Bianca Rojas', '46433276', '2014-01-27', 11,
    'Colombia', '1549', '1708',
    'Mesa Zonal Oeste', 'Consulta reiterada sin adulto acompanante estable.',
    '2025-09-27 15:30:00',
    3, 2, 4, 3
),
(
    12, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Delfina Ponce', '44001794', '2020-01-03', 5,
    'Merlo', '1039', '1702',
    NULL, 'Intervencion policial en el domicilio por conflicto familiar.',
    '2025-10-05 09:15:00',
    4, 3, 5, 4
),
(
    13, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Bianca Ojeda', '45100721', '2014-08-19', 11,
    'Dorrego', '1158', '1743',
    'Mesa Central', 'Se solicita acompanamiento para tratamiento cronico.',
    '2025-10-14 09:45:00',
    5, 1, 5, 2
),
(
    14, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Julian Ferreyra', '44616003', '2016-02-13', 9,
    'Belgrano', '4231', '1708',
    NULL, 'Se detecta dificultad para sostener la escolaridad.',
    '2025-10-23 13:00:00',
    1, 2, 3, 1
),
(
    15, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Amparo Bustos', '47637363', '2020-09-07', 5,
    'Alsina', '3319', '1744',
    'Mesa Zonal Sur', 'Esquema de vacunacion incompleto y controles pediatricos vencidos.',
    '2025-11-07 17:15:00',
    5, 1, 3, 3
),
(
    16, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Delfina Barrios', '49416124', '2011-01-05', 14,
    'Dorrego', '3244', '1704',
    NULL, 'Derivacion por seguimiento nutricional.',
    '2025-11-18 10:15:00',
    5, 3, 2, 4
),
(
    17, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Malena Cardozo', '47923355', '2015-07-10', 10,
    'Independencia', '4369', '1743',
    NULL, 'Preceptoria detecta descuido en higiene y alimentacion.',
    '2025-11-27 15:45:00',
    2, 1, 3, 2
),
(
    18, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Renata Zarate', '49623714', '2012-07-18', 13,
    'Asconape', '4460', '1742',
    'Mesa Central', 'Se reiteran inasistencias y episodios de conflicto en el aula.',
    '2025-12-06 10:30:00',
    2, 2, 1, 2
),
(
    19, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Ignacio Ojeda', '47657876', '2021-05-04', 4,
    'Dorrego', '920', '1702',
    NULL, 'Tutora informa cambios de conducta y aislamiento.',
    '2025-12-21 08:30:00',
    2, 3, 1, 3
),
(
    20, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Joaquin Cardozo', '46156224', '2018-01-14', 7,
    'Belgrano', '2588', '1744',
    'Mesa Zonal Oeste', 'Intervencion policial en el domicilio por conflicto familiar.',
    '2025-12-25 09:15:00',
    4, 4, 1, 2
),
(
    21, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Thiago Nunez', '47881155', '2018-04-20', 8,
    'Uruguay', '2441', '1743',
    NULL, 'Se recibe denuncia por violencia en el grupo conviviente.',
    '2026-01-09 13:30:00',
    4, 1, 1, 2
),
(
    22, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Josefina Godoy', '47495000', '2012-02-10', 14,
    'Nemesio Alvarez', '509', '1746',
    'Mesa Zonal Oeste', 'Ingresa por guardia con cuadro respiratorio y controles atrasados.',
    '2026-01-21 16:30:00',
    3, 3, 5, 1
),
(
    23, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Julieta Gimenez', '46535382', '2018-11-21', 8,
    'Paraguay', '3196', '1708',
    NULL, 'Docente reporta ausentismo sostenido y falta de utiles.',
    '2026-01-30 10:30:00',
    1, 1, 4, 3
),
(
    24, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Ramiro Nunez', '44195974', '2009-03-08', 17,
    'Los Andes', '2628', '1742',
    NULL, 'La escuela no logra contacto con el adulto responsable.',
    '2026-02-07 15:45:00',
    1, 1, 3, 2
),
(
    25, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Julian Cardozo', '46663365', '2018-09-25', 8,
    'Mitre', '1867', '1746',
    NULL, 'La escuela no logra contacto con el adulto responsable.',
    '2026-02-21 11:45:00',
    1, 1, 1, 2
),
(
    26, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Dante Vera', '47012423', '2018-04-12', 8,
    'Nemesio Alvarez', '1346', '1746',
    NULL, 'Se recibe denuncia por violencia en el grupo conviviente.',
    '2026-03-04 15:30:00',
    4, 1, 4, 1
),
(
    27, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Julian Ponce', '44706382', '2011-11-06', 15,
    'Independencia', '200', '1702',
    NULL, 'Ingresa por guardia con cuadro respiratorio y controles atrasados.',
    '2026-03-09 12:15:00',
    3, 4, 3, 2
),
(
    28, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Alma Bustos', '47264945', '2015-02-05', 11,
    'Nemesio Alvarez', '1378', '1704',
    'Mesa Central', 'Se constata bajo peso para la edad.',
    '2026-03-19 12:00:00',
    3, 2, 5, 4
),
(
    29, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Emilia Barrios', '48330118', '2017-09-06', 9,
    'Dorrego', '282', '1744',
    'Mesa Central', 'La escuela no logra contacto con el adulto responsable.',
    '2026-04-01 16:15:00',
    1, 3, 2, 4
),
(
    30, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Julieta Arias', '44900882', '2021-06-16', 5,
    'Independencia', '2899', '1708',
    'Mesa Zonal Sur', 'Derivacion desde programa de acompanamiento familiar.',
    '2026-04-09 12:30:00',
    7, 2, 1, 2
),
(
    31, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Martina Zarate', '44579106', '2009-06-03', 17,
    'Merlo', '1429', '1704',
    'Mesa Zonal Sur', 'Derivacion desde programa de acompanamiento familiar.',
    '2026-04-24 12:30:00',
    7, 3, 1, 1
),
(
    32, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Malena Ferreyra', '49781102', '2011-04-28', 15,
    'Nemesio Alvarez', '1314', '1708',
    'Mesa Zonal Sur', 'Consulta reiterada sin adulto acompanante estable.',
    '2026-05-03 17:45:00',
    3, 2, 3, 2
),
(
    33, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Bruno Vera', '45219387', '2010-08-09', 16,
    'Asconape', '1059', '1704',
    'Mesa Zonal Norte', 'Derivacion por seguimiento nutricional.',
    '2026-05-17 13:15:00',
    5, 2, 3, 4
),
(
    34, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Lorenzo Correa', '49309874', '2022-08-22', 4,
    'Catamarca', '2757', '1744',
    NULL, 'Derivacion desde programa de acompanamiento familiar.',
    '2026-05-26 11:45:00',
    7, 2, 5, 3
),
(
    35, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Lautaro Correa', '47992497', '2014-10-14', 12,
    'Merlo', '1039', '1746',
    'Mesa Central', 'Derivacion desde programa de acompanamiento familiar.',
    '2026-06-06 08:00:00',
    7, 3, 4, 3
),
(
    36, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Felipe Ledesma', '44095572', '2015-04-18', 11,
    'Nemesio Alvarez', '1449', '1746',
    'Mesa Central', 'Se detecta dificultad para sostener la escolaridad.',
    '2026-06-16 11:45:00',
    1, 2, 2, 3
),
(
    37, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Ramiro Ojeda', '44373117', '2022-05-14', 4,
    'Piovano', '2845', '1704',
    NULL, 'Tutora informa cambios de conducta y aislamiento.',
    '2026-06-22 16:15:00',
    2, 4, 5, 3
),
(
    38, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Ignacio Medina', '48032227', '2013-03-01', 13,
    'Catamarca', '2291', '1702',
    'Mesa Central', 'Se evalua acceso a prestaciones sociales.',
    '2026-07-05 15:15:00',
    7, 4, 3, 1
),
(
    39, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Benjamin Frias', '49170822', '2013-05-16', 13,
    'Piovano', '2654', '1746',
    NULL, 'Se detecta dificultad para sostener la escolaridad.',
    '2026-07-17 17:30:00',
    1, 4, 5, 2
),
(
    40, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Julian Gimenez', '49111640', '2010-11-04', 16,
    'Paraguay', '4211', '1743',
    'Mesa Zonal Sur', 'Preceptoria detecta descuido en higiene y alimentacion.',
    '2026-07-26 11:15:00',
    2, 1, 1, 4
),
(
    41, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Ignacio Duarte', '46732677', '2021-11-27', 5,
    'Victorica', '1304', '1746',
    NULL, 'Ingresa por guardia con cuadro respiratorio y controles atrasados.',
    '2026-08-07 17:15:00',
    3, 4, 4, 3
),
(
    42, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Antonella Miranda', '46991804', '2021-09-23', 5,
    'Dorrego', '1310', '1708',
    'Mesa Zonal Norte', 'Preceptoria detecta descuido en higiene y alimentacion.',
    '2026-08-15 10:00:00',
    2, 2, 4, 1
),
(
    43, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Martina Herrera', '47412451', '2022-11-24', 4,
    'Piovano', '111', '1744',
    'Mesa Zonal Norte', 'Se reiteran inasistencias y episodios de conflicto en el aula.',
    '2026-08-27 16:00:00',
    2, 1, 3, 3
);

SET IDENTITY_INSERT Formulario OFF;

-- Criterios de cada caso nuevo
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES
(9, 35),
(9, 17),
(9, 36),
(9, 26),
(10, 17),
(10, 32),
(11, 5),
(11, 18),
(11, 32),
(12, 18),
(12, 23),
(12, 10),
(12, 1),
(13, 33),
(13, 27),
(13, 25),
(14, 20),
(14, 29),
(14, 21),
(14, 8),
(15, 12),
(15, 3),
(15, 35),
(15, 4),
(16, 27),
(16, 6),
(16, 25),
(16, 20),
(17, 7),
(17, 14),
(17, 15),
(18, 18),
(18, 36),
(18, 37),
(18, 14),
(19, 38),
(19, 5),
(19, 19),
(20, 36),
(20, 37),
(20, 23),
(20, 21),
(21, 28),
(21, 2),
(22, 40),
(22, 8),
(23, 15),
(23, 9),
(23, 12),
(24, 6),
(24, 12),
(24, 36),
(24, 3),
(25, 26),
(25, 24),
(26, 32),
(26, 1),
(27, 38),
(27, 20),
(27, 37),
(27, 3),
(28, 19),
(28, 23),
(28, 9),
(28, 25),
(29, 1),
(29, 24),
(29, 5),
(29, 20),
(30, 36),
(30, 34),
(31, 36),
(31, 22),
(31, 21),
(31, 32),
(32, 9),
(32, 28),
(32, 18),
(32, 22),
(33, 30),
(33, 26),
(33, 2),
(33, 36),
(34, 12),
(34, 1),
(34, 18),
(34, 36),
(35, 2),
(35, 14),
(35, 30),
(36, 37),
(36, 27),
(37, 39),
(37, 31),
(37, 17),
(38, 20),
(38, 14),
(38, 38),
(39, 12),
(39, 5),
(39, 36),
(40, 33),
(40, 14),
(41, 37),
(41, 4),
(42, 32),
(42, 35),
(42, 2),
(42, 20),
(43, 38),
(43, 17),
(43, 22);

-- Historial de los casos ya tomados
SET IDENTITY_INSERT Historial ON;
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES
(10, 9, 4, '2025-09-07 10:00:00', 'Caso asignado para evaluacion inicial'),
(11, 9, 4, '2025-10-14 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(12, 11, 4, '2025-09-29 10:00:00', 'Caso asignado para evaluacion inicial'),
(13, 12, 5, '2025-10-07 10:00:00', 'Caso asignado para evaluacion inicial'),
(14, 14, 3, '2025-10-25 10:00:00', 'Caso asignado para evaluacion inicial'),
(15, 16, 2, '2025-11-20 10:00:00', 'Caso asignado para evaluacion inicial'),
(16, 18, 1, '2025-12-08 10:00:00', 'Caso asignado para evaluacion inicial'),
(17, 19, 1, '2025-12-23 10:00:00', 'Caso asignado para evaluacion inicial'),
(18, 20, 1, '2025-12-27 10:00:00', 'Caso asignado para evaluacion inicial'),
(19, 20, 1, '2026-02-12 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(20, 22, 5, '2026-01-23 10:00:00', 'Caso asignado para evaluacion inicial'),
(21, 27, 3, '2026-03-11 10:00:00', 'Caso asignado para evaluacion inicial'),
(22, 27, 3, '2026-04-23 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(23, 28, 5, '2026-03-21 10:00:00', 'Caso asignado para evaluacion inicial'),
(24, 29, 2, '2026-04-03 10:00:00', 'Caso asignado para evaluacion inicial'),
(25, 30, 1, '2026-04-11 10:00:00', 'Caso asignado para evaluacion inicial'),
(26, 31, 1, '2026-04-26 10:00:00', 'Caso asignado para evaluacion inicial'),
(27, 32, 3, '2026-05-05 10:00:00', 'Caso asignado para evaluacion inicial'),
(28, 33, 3, '2026-05-19 10:00:00', 'Caso asignado para evaluacion inicial'),
(29, 34, 5, '2026-05-28 10:00:00', 'Caso asignado para evaluacion inicial'),
(30, 35, 4, '2026-06-08 10:00:00', 'Caso asignado para evaluacion inicial'),
(31, 36, 2, '2026-06-18 10:00:00', 'Caso asignado para evaluacion inicial'),
(32, 37, 5, '2026-06-24 10:00:00', 'Caso asignado para evaluacion inicial'),
(33, 37, 5, '2026-08-12 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(34, 38, 3, '2026-07-07 10:00:00', 'Caso asignado para evaluacion inicial'),
(35, 38, 3, '2026-07-28 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(36, 39, 5, '2026-07-19 10:00:00', 'Caso asignado para evaluacion inicial'),
(37, 39, 5, '2026-08-17 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(38, 41, 4, '2026-08-09 10:00:00', 'Caso asignado para evaluacion inicial'),
(39, 41, 4, '2026-08-29 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(40, 42, 4, '2026-08-17 10:00:00', 'Caso asignado para evaluacion inicial');
SET IDENTITY_INSERT Historial OFF;

PRINT 'Casos cargados: 43 formularios con criterios e historial';
