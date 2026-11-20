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
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    1, 'Carlos Gómez', 'cgomez@gmail.com', '011-6734-2210',
    'Sofía Gómez', '45123678', '2015-07-22', 10,
    'Italia', '1410', '1663',
    1, 'Niña con ausentismo reiterado. Docente detectó signos de negligencia en cuidados básicos.',
    '2026-03-15 09:30:00',
    1, 2, NULL, 2, -34.546694, -58.711039
);

-- Caso 2: Crítico - Sin asignar
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    2, 'Dra. Mónica Ruiz', 'mruiz@hospital.ar', '011-4589-0000',
    'Mateo Fernández', '46234567', '2016-03-10', 9,
    'Braille Luis', '1220', '1663',
    0, 'Menor ingresado por desnutrición severa. Familia en situación de calle.',
    '2026-03-18 14:20:00',
    3, 2, NULL, 1, -34.573856, -58.68768
);

-- Caso 3: Media - Sin asignar  
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    3, 'Prof. Roberto Sánchez', 'rsanchez@es12.ar', '011-4567-1234',
    'Valentina Morales', '44567890', '2012-11-05', 13,
    'Tomas A Edison', '3820', '1663',
    1, 'Adolescente con problemática de conducta. Antecedentes de violencia familiar.',
    '2026-03-19 10:15:00',
    2, 2, NULL, 3, -34.551345, -58.748112
);

-- Caso 4: Alto - En progreso
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    4, 'Lic. Patricia Rojas', 'projas@dessocial.ar', '011-4523-6000',
    'Lucas Ramírez', '45890123', '2014-05-18', 11,
    'Echeverria', '1090', '1663',
    1, 'Familia derivada por situación de violencia de género. Seguimiento en curso.',
    '2026-03-10 11:00:00',
    7, 2, 1, 2, -34.560918, -58.677448
);

-- Caso 5: Medio - En progreso
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    5, 'Dra. Ana Silva', 'asilva@cs8.ar', '011-4534-5678',
    'Camila Torres', '46123456', '2017-08-22', 8,
    'Florencio Varela', '1290', '1663',
    0, 'Menor sin controles de salud. Falta de vacunación.',
    '2026-03-12 15:45:00',
    5, 2, 2, 3, -34.58498, -58.701847
);

-- Caso 6: Alto - Demorado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    6, 'Of. Comisario López', 'clopez@policia.ar', '011-4523-9999',
    'Thiago Benítez', '45678901', '2013-01-30', 13,
    'Rodriguez Pena', '3860', '1663',
    1, 'Menor encontrado en situación de calle. Pendiente contacto con familiares.',
    '2026-03-05 16:30:00',
    4, 3, 2, 2, -34.566326, -58.730669
);

-- Caso 7: Medio - Demorado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    7, 'Juez Martín Díaz', 'mdiaz@judicial.ar', '011-4598-7777',
    'Abril Castillo', '44234567', '2011-09-12', 14,
    'Monteagudo', '3070', '1663',
    1, 'Caso derivado por juzgado. Aguarda informe técnico.',
    '2026-02-28 09:00:00',
    6, 3, 2, 3, -34.544013, -58.740929
);

-- Caso 8: Bajo - Terminado
INSERT INTO Formulario (
    Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante,
    NombreMenor, DNI, FechaNacimiento, Edad,
    Calle, Altura, CodigoPostal,
    MesaArticulacion, Comentarios, FechaCarga,
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES (
    8, 'Prof. Andrea Paz', 'apaz@ep5.ar', '011-4523-7890',
    'Nicolás Vargas', '46345678', '2016-04-15', 9,
    'C C Vigil', '2350', '1663',
    0, 'Seguimiento preventivo. Caso cerrado exitosamente tras articulación familiar.',
    '2026-02-20 10:30:00',
    1, 4, 1, 4, -34.558663, -58.743612
);

SET IDENTITY_INSERT Formulario OFF;

-- =============================================
-- Historial de algunos casos
-- =============================================

SET IDENTITY_INSERT Historial ON;

-- Historial Caso 4 (En progreso)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(1, 4, 1, '2026-03-10 11:30:00', 'Caso asignado para evaluación inicial'),
(2, 4, 1, '2026-03-11 14:00:00', 'Primera visita domiciliaria realizada. Se constató situación de riesgo.');

-- Historial Caso 5 (En progreso)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(3, 5, 2, '2026-03-12 16:00:00', 'Caso asignado'),
(4, 5, 2, '2026-03-14 10:30:00', 'Articulación con centro de salud para recuperar esquema de vacunación');

-- Historial Caso 6 (Demorado)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(5, 6, 2, '2026-03-05 17:00:00', 'Caso recibido desde comisaría'),
(6, 6, 2, '2026-03-08 11:00:00', 'No se logra contacto con referentes familiares. Pendiente gestión de alojamiento transitorio.');

-- Historial Caso 8 (Terminado)
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES 
(7, 8, 1, '2026-02-20 11:00:00', 'Inicio de seguimiento'),
(8, 8, 1, '2026-03-01 15:00:00', 'Familia responde positivamente. Articulación con programas sociales efectiva.'),
(9, 8, 1, '2026-03-15 10:00:00', 'Cierre de caso. Familia vinculada con red de apoyo comunitaria.');

SET IDENTITY_INSERT Historial OFF;

-- =============================================
-- Detalles del historial
-- =============================================

SET IDENTITY_INSERT HistorialDetalle ON;

INSERT INTO HistorialDetalle (Id, IdHistorial, CampoModificado, ValorAnterior, ValorNuevo) VALUES 
(1, 1, 'IdUsuarioResponsable', NULL, 'Supervisor ResQ'),
(2, 5, 'IdEstado', 'En Progreso', 'Demorado'),
(3, 9, 'IdEstado', 'En Progreso', 'Terminado');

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
    EntidadId, IdEstado, IdUsuarioResponsable, IdPrioridad, Latitud, Longitud
) VALUES
(
    9, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Lautaro Sosa', '49220312', '2011-11-04', 14,
    'Tupac Amaru', '2460', '1663',
    1, 'Se recibe denuncia por violencia en el grupo conviviente.',
    '2025-09-05 15:15:00',
    4, 4, 2, 3, -34.546814, -58.728412
),
(
    10, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Julian Barrios', '46469389', '2010-07-07', 15,
    'Almafuerte', '1170', '1663',
    1, 'Derivacion desde programa de acompanamiento familiar.',
    '2025-09-14 08:15:00',
    7, 2, NULL, 3, -34.557561, -58.671256
),
(
    11, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Bianca Rojas', '46433276', '2014-01-27', 11,
    'Juan Artigue', '790', '1663',
    1, 'Consulta reiterada sin adulto acompanante estable.',
    '2025-09-27 15:30:00',
    3, 2, 2, 3, -34.57796, -58.707599
),
(
    12, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Delfina Ponce', '44001794', '2020-01-03', 5,
    'Pampa', '310', '1663',
    0, 'Intervencion policial en el domicilio por conflicto familiar.',
    '2025-10-05 09:15:00',
    4, 3, 2, 4, -34.549968, -58.684982
),
(
    13, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Bianca Ojeda', '45100721', '2014-08-19', 11,
    'Pedro Ignacio Rivera', '3940', '1663',
    1, 'Se solicita acompanamiento para tratamiento cronico.',
    '2025-10-14 09:45:00',
    5, 2, NULL, 2, -34.55463, -58.768988
),
(
    14, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Julian Ferreyra', '44616003', '2016-02-13', 9,
    'Isabel la Catolica', '2730', '1663',
    0, 'Se detecta dificultad para sostener la escolaridad.',
    '2025-10-23 13:00:00',
    1, 2, 2, 1, -34.566633, -58.75801
),
(
    15, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Amparo Bustos', '47637363', '2020-09-07', 5,
    'Av Remigio Lopez', '3170', '1663',
    1, 'Esquema de vacunacion incompleto y controles pediatricos vencidos.',
    '2025-11-07 17:15:00',
    5, 2, NULL, 3, -34.555795, -58.75402
),
(
    16, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Delfina Barrios', '49416124', '2011-01-05', 14,
    'Libertad', '540', '1663',
    0, 'Derivacion por seguimiento nutricional.',
    '2025-11-18 10:15:00',
    5, 3, 1, 4, -34.558376, -58.709852
),
(
    17, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Malena Cardozo', '47923355', '2015-07-10', 10,
    'las Malvinas', '2560', '1663',
    0, 'Preceptoria detecta descuido en higiene y alimentacion.',
    '2025-11-27 15:45:00',
    2, 2, NULL, 2, -34.545285, -58.733265
),
(
    18, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Renata Zarate', '49623714', '2012-07-18', 13,
    'Conesa', '1270', '1663',
    1, 'Se reiteran inasistencias y episodios de conflicto en el aula.',
    '2025-12-06 10:30:00',
    2, 2, 1, 2, -34.548047, -58.704654
),
(
    19, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Ignacio Ojeda', '47657876', '2021-05-04', 4,
    'Salta', '2640', '1663',
    0, 'Tutora informa cambios de conducta y aislamiento.',
    '2025-12-21 08:30:00',
    2, 3, 1, 3, -34.580505, -58.687606
),
(
    20, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Joaquin Cardozo', '46156224', '2018-01-14', 7,
    'Leon Gallardo', '880', '1663',
    1, 'Intervencion policial en el domicilio por conflicto familiar.',
    '2025-12-25 09:15:00',
    4, 4, 1, 2, -34.560646, -58.682582
),
(
    21, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Thiago Nunez', '47881155', '2018-04-20', 8,
    'San Martin', '3470', '1663',
    0, 'Se recibe denuncia por violencia en el grupo conviviente.',
    '2026-01-09 13:30:00',
    4, 2, NULL, 2, -34.580955, -58.706185
),
(
    22, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Josefina Godoy', '47495000', '2012-02-10', 14,
    'Mtro Eduardo Ferreyra', '2580', '1663',
    1, 'Ingresa por guardia con cuadro respiratorio y controles atrasados.',
    '2026-01-21 16:30:00',
    3, 3, 2, 1, -34.560704, -58.75358
),
(
    23, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Julieta Gimenez', '46535382', '2018-11-21', 8,
    'Haedo', '1240', '1663',
    0, 'Docente reporta ausentismo sostenido y falta de utiles.',
    '2026-01-30 10:30:00',
    1, 2, NULL, 3, -34.552731, -58.699963
),
(
    24, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Ramiro Nunez', '44195974', '2009-03-08', 17,
    'Mariano Moreno', '1980', '1663',
    0, 'La escuela no logra contacto con el adulto responsable.',
    '2026-02-07 15:45:00',
    1, 2, NULL, 2, -34.564048, -58.691079
),
(
    25, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Julian Cardozo', '46663365', '2018-09-25', 8,
    'Zuviria', '830', '1663',
    0, 'La escuela no logra contacto con el adulto responsable.',
    '2026-02-21 11:45:00',
    1, 2, NULL, 2, -34.553325, -58.709815
),
(
    26, 'Of. Ramon Coria', 'rcoria@policia.ar', '011-4523-9999',
    'Dante Vera', '47012423', '2018-04-12', 8,
    'Defensa', '1850', '1663',
    0, 'Se recibe denuncia por violencia en el grupo conviviente.',
    '2026-03-04 15:30:00',
    4, 2, NULL, 1, -34.562648, -58.740091
),
(
    27, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Julian Ponce', '44706382', '2011-11-06', 15,
    'Rosetti', '2650', '1663',
    0, 'Ingresa por guardia con cuadro respiratorio y controles atrasados.',
    '2026-03-09 12:15:00',
    3, 4, 2, 2, -34.526323, -58.715934
),
(
    28, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Alma Bustos', '47264945', '2015-02-05', 11,
    'Rio Iguazu', '710', '1663',
    1, 'Se constata bajo peso para la edad.',
    '2026-03-19 12:00:00',
    3, 2, 2, 4, -34.57102, -58.700812
),
(
    29, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Emilia Barrios', '48330118', '2017-09-06', 9,
    'Primera Junta', '1770', '1663',
    1, 'La escuela no logra contacto con el adulto responsable.',
    '2026-04-01 16:15:00',
    1, 3, 1, 4, -34.537079, -58.728186
),
(
    30, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Julieta Arias', '44900882', '2021-06-16', 5,
    'Sourdeaux', '2170', '1663',
    1, 'Derivacion desde programa de acompanamiento familiar.',
    '2026-04-09 12:30:00',
    7, 2, 1, 2, -34.56634, -58.69614
),
(
    31, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Martina Zarate', '44579106', '2009-06-03', 17,
    'la Nina', '3500', '1663',
    1, 'Derivacion desde programa de acompanamiento familiar.',
    '2026-04-24 12:30:00',
    7, 3, 1, 1, -34.561365, -58.767699
),
(
    32, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Malena Ferreyra', '49781102', '2011-04-28', 15,
    'Andrade Olegario V', '610', '1663',
    1, 'Consulta reiterada sin adulto acompanante estable.',
    '2026-05-03 17:45:00',
    3, 2, 2, 2, -34.550462, -58.678964
),
(
    33, 'Enf. Silvia Caceres', 'scaceres@cs8.ar', '011-4534-5678',
    'Bruno Vera', '45219387', '2010-08-09', 16,
    'Serrano', '2060', '1663',
    1, 'Derivacion por seguimiento nutricional.',
    '2026-05-17 13:15:00',
    5, 2, 2, 4, -34.535059, -58.714074
),
(
    34, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Lorenzo Correa', '49309874', '2022-08-22', 4,
    'Brigadier Juan Manuel de Rosas', '910', '1663',
    0, 'Derivacion desde programa de acompanamiento familiar.',
    '2026-05-26 11:45:00',
    7, 2, 2, 3, -34.59456, -58.720679
),
(
    35, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Lautaro Correa', '47992497', '2014-10-14', 12,
    'Dorrego', '790', '1663',
    1, 'Derivacion desde programa de acompanamiento familiar.',
    '2026-06-06 08:00:00',
    7, 3, 2, 3, -34.540874, -58.694237
),
(
    36, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Felipe Ledesma', '44095572', '2015-04-18', 11,
    'Jujuy', '780', '1663',
    1, 'Se detecta dificultad para sostener la escolaridad.',
    '2026-06-16 11:45:00',
    1, 2, 1, 3, -34.571894, -58.677314
),
(
    37, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Ramiro Ojeda', '44373117', '2022-05-14', 4,
    'Munoz', '2640', '1663',
    0, 'Tutora informa cambios de conducta y aislamiento.',
    '2026-06-22 16:15:00',
    2, 4, 2, 3, -34.532009, -58.720265
),
(
    38, 'Lic. Noelia Franco', 'nfranco@dessocial.ar', '011-4523-6000',
    'Ignacio Medina', '48032227', '2013-03-01', 13,
    'Intendente Arricau', '300', '1663',
    1, 'Se evalua acceso a prestaciones sociales.',
    '2026-07-05 15:15:00',
    7, 4, 2, 1, -34.52684, -58.729662
),
(
    39, 'Lic. Marina Duarte', 'mduarte@ep5.ar', '011-4523-7890',
    'Benjamin Frias', '49170822', '2013-05-16', 13,
    'Rio Negro', '1920', '1663',
    0, 'Se detecta dificultad para sostener la escolaridad.',
    '2026-07-17 17:30:00',
    1, 4, 2, 2, -34.564455, -58.661238
),
(
    40, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Julian Gimenez', '49111640', '2010-11-04', 16,
    'Aconquija', '180', '1663',
    1, 'Preceptoria detecta descuido en higiene y alimentacion.',
    '2026-07-26 11:15:00',
    2, 2, NULL, 4, -34.555291, -58.694186
),
(
    41, 'Dra. Laura Pini', 'lpini@hospital.ar', '011-4589-0000',
    'Ignacio Duarte', '46732677', '2021-11-27', 5,
    'la Plata', '1500', '1663',
    0, 'Ingresa por guardia con cuadro respiratorio y controles atrasados.',
    '2026-08-07 17:15:00',
    3, 4, 2, 3, -34.561581, -58.684351
),
(
    42, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Antonella Miranda', '46991804', '2021-09-23', 5,
    'Rio Tercero', '2760', '1663',
    1, 'Preceptoria detecta descuido en higiene y alimentacion.',
    '2026-08-15 10:00:00',
    2, 2, 2, 1, -34.584129, -58.685331
),
(
    43, 'Prof. Sergio Iglesias', 'siglesias@es12.ar', '011-4567-1234',
    'Martina Herrera', '47412451', '2022-11-24', 4,
    'Gral Pinto', '2410', '1663',
    1, 'Se reiteran inasistencias y episodios de conflicto en el aula.',
    '2026-08-27 16:00:00',
    2, 2, NULL, 3, -34.554006, -58.74236
);

SET IDENTITY_INSERT Formulario OFF;

-- Criterios de cada caso (ids segun los grupos de INSERT_RESQ.sql)
INSERT INTO FormularioCriterio (IdFormulario, IdCriterio) VALUES
(1, 22),
(1, 48),
(2, 5),
(2, 55),
(3, 31),
(3, 30),
(4, 40),
(4, 30),
(5, 15),
(5, 8),
(6, 55),
(6, 54),
(7, 42),
(7, 23),
(8, 59),
(8, 26),
(9, 37),
(9, 30),
(9, 22),
(10, 3),
(10, 54),
(10, 22),
(10, 33),
(11, 13),
(11, 18),
(12, 24),
(12, 13),
(12, 60),
(13, 23),
(13, 53),
(13, 57),
(13, 14),
(14, 42),
(14, 37),
(15, 9),
(15, 35),
(15, 39),
(16, 7),
(16, 49),
(17, 2),
(17, 18),
(17, 36),
(18, 5),
(18, 7),
(18, 34),
(19, 41),
(19, 33),
(20, 40),
(20, 25),
(20, 39),
(20, 9),
(21, 22),
(21, 27),
(21, 38),
(22, 11),
(22, 12),
(22, 27),
(23, 47),
(23, 36),
(23, 31),
(24, 39),
(24, 64),
(25, 53),
(25, 49),
(25, 24),
(25, 2),
(26, 1),
(26, 58),
(26, 34),
(27, 23),
(27, 37),
(27, 46),
(28, 36),
(28, 35),
(28, 20),
(28, 19),
(29, 4),
(29, 51),
(29, 20),
(29, 38),
(30, 6),
(30, 52),
(31, 42),
(31, 2),
(32, 64),
(32, 30),
(32, 25),
(33, 64),
(33, 30),
(33, 59),
(34, 8),
(34, 40),
(34, 10),
(35, 59),
(35, 65),
(36, 26),
(36, 48),
(36, 50),
(37, 26),
(37, 35),
(38, 19),
(38, 40),
(39, 57),
(39, 9),
(39, 26),
(40, 63),
(40, 17),
(40, 8),
(40, 2),
(41, 15),
(41, 35),
(42, 5),
(42, 60),
(42, 25),
(43, 15),
(43, 8),
(43, 49),
(43, 43);

-- Historial de los casos ya tomados
SET IDENTITY_INSERT Historial ON;
INSERT INTO Historial (Id, IdFormulario, IdUsuario, FechaCambio, Comentario) VALUES
(10, 9, 2, '2025-09-07 10:00:00', 'Caso asignado para evaluacion inicial'),
(11, 9, 2, '2025-10-14 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(12, 11, 2, '2025-09-29 10:00:00', 'Caso asignado para evaluacion inicial'),
(13, 12, 2, '2025-10-07 10:00:00', 'Caso asignado para evaluacion inicial'),
(14, 14, 2, '2025-10-25 10:00:00', 'Caso asignado para evaluacion inicial'),
(15, 16, 1, '2025-11-20 10:00:00', 'Caso asignado para evaluacion inicial'),
(16, 18, 1, '2025-12-08 10:00:00', 'Caso asignado para evaluacion inicial'),
(17, 19, 1, '2025-12-23 10:00:00', 'Caso asignado para evaluacion inicial'),
(18, 20, 1, '2025-12-27 10:00:00', 'Caso asignado para evaluacion inicial'),
(19, 20, 1, '2026-02-12 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(20, 22, 2, '2026-01-23 10:00:00', 'Caso asignado para evaluacion inicial'),
(21, 27, 2, '2026-03-11 10:00:00', 'Caso asignado para evaluacion inicial'),
(22, 27, 2, '2026-04-23 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(23, 28, 2, '2026-03-21 10:00:00', 'Caso asignado para evaluacion inicial'),
(24, 29, 1, '2026-04-03 10:00:00', 'Caso asignado para evaluacion inicial'),
(25, 30, 1, '2026-04-11 10:00:00', 'Caso asignado para evaluacion inicial'),
(26, 31, 1, '2026-04-26 10:00:00', 'Caso asignado para evaluacion inicial'),
(27, 32, 2, '2026-05-05 10:00:00', 'Caso asignado para evaluacion inicial'),
(28, 33, 2, '2026-05-19 10:00:00', 'Caso asignado para evaluacion inicial'),
(29, 34, 2, '2026-05-28 10:00:00', 'Caso asignado para evaluacion inicial'),
(30, 35, 2, '2026-06-08 10:00:00', 'Caso asignado para evaluacion inicial'),
(31, 36, 1, '2026-06-18 10:00:00', 'Caso asignado para evaluacion inicial'),
(32, 37, 2, '2026-06-24 10:00:00', 'Caso asignado para evaluacion inicial'),
(33, 37, 2, '2026-08-12 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(34, 38, 2, '2026-07-07 10:00:00', 'Caso asignado para evaluacion inicial'),
(35, 38, 2, '2026-07-28 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(36, 39, 2, '2026-07-19 10:00:00', 'Caso asignado para evaluacion inicial'),
(37, 39, 2, '2026-08-17 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(38, 41, 2, '2026-08-09 10:00:00', 'Caso asignado para evaluacion inicial'),
(39, 41, 2, '2026-08-29 16:00:00', 'Cierre de caso: familia vinculada a la red de apoyo'),
(40, 42, 2, '2026-08-17 10:00:00', 'Caso asignado para evaluacion inicial');
SET IDENTITY_INSERT Historial OFF;

PRINT 'Casos cargados: 43 formularios con criterios e historial';
