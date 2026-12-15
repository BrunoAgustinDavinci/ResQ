USE ResQ;
GO

-- =============================================
-- NIVEL 0: Tablas maestras (sin dependencias)
-- =============================================

-- Roles del sistema
SET IDENTITY_INSERT Rol ON;
INSERT INTO Rol (Id, Nombre) VALUES 
(1, 'Supervisor'),
(2, 'Operador');
SET IDENTITY_INSERT Rol OFF;

-- Estados de las situaciones
SET IDENTITY_INSERT Estado ON;
INSERT INTO Estado (Id, Nombre, Orden, ColorHex, ColorBootstrap, EsInicial, EsFinal, EsArchivo) VALUES
(2, 'En Progreso',    1, '#2C7A8C', 'info',      1, 0, 0),
(3, 'Demorado',       2, '#C0532B', 'warning',   0, 0, 0),
(4, 'Terminado',      3, '#4F7A5A', 'success',   0, 1, 0),
(5, 'Archivado',      4, '#8A8178', 'secondary', 0, 1, 1);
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
INSERT INTO Entidad (Id, Nombre, Direccion, Telefono, Mail, SitioWeb, EsGenerica) VALUES
(1, 'Hospital Santa María', 'Defensa &, B1663 San Miguel, Provincia de Buenos Aires', '01146644652', NULL, NULL, 0),
(2, 'Hospital Municipal Dr. Raúl F. Larcade', 'Av. Pte. J. D. Perón 2311, B1663 San Miguel, Provincia de Buenos Aires', NULL, NULL, NULL, 0),
(3, 'Municipalidad de San Miguel', 'Domingo Faustino Sarmiento 1551, San Miguel, Provincia de Buenos Aires, Argentina', NULL, NULL, 'https://www.msm.gov.ar/', 0),
(4, 'Hogar Nuestra Señora Del Refugio', 'B1663HOA, Cnel. L. M. Argüero 2237, B1663HOA San Miguel, Provincia de Buenos Aires', NULL, NULL, NULL, 0),
(5, 'E.P N°3 Hipolito Yrigoyen', 'Conesa 1301-1369, B1662DFA, B1662DFA Muñiz, Provincia de Buenos Aires', '01128456594', NULL, NULL, 0),
(6, 'Escuela N 1 - San Miguel', 'Av. Dr. Ricardo Balbín 1254, B1663NCZ Gran Buenos Aires, Provincia de Buenos Aires', NULL, NULL, NULL, 0),
(7, 'Hospital Larcade', 'B1663 San Miguel, Provincia de Buenos Aires', NULL, NULL, NULL, 0),
(8, 'Fundación ABBA', 'Serrano 1388, B1663 San Miguel, Provincia de Buenos Aires', '11 5105-4975', NULL, 'http://www.fundacionabba.com.ar/', 0),
(9, 'Comisaría San Miguel 1° - San Miguel', 'GDP, Leandro N. Alem 1857, B1663 San Miguel, Provincia de Buenos Aires', '01146649333', NULL, NULL, 0),
(10, 'Tribunales de Familia de San Miguel', 'Av. Dr. Ricardo Balbín 3100, B1663NEF San Miguel, Provincia de Buenos Aires', '01148720700', NULL, NULL, 0),
(11, 'Entidad Genérica', NULL, NULL, NULL, NULL, 1);
SET IDENTITY_INSERT Entidad OFF;

-- Grupos de evaluación (para los criterios)
SET IDENTITY_INSERT Grupo ON;
INSERT INTO Grupo (Id, Nombre) VALUES
(1, 'Salud'),
(2, 'Educación'),
(3, 'Violencias'),
(4, 'Vulnerabilidad social'),
(5, 'Discapacidad');
SET IDENTITY_INSERT Grupo OFF;

-- =============================================
-- NIVEL 1: Dependen de las maestras
-- =============================================

-- Usuarios del sistema (trabajadoras sociales)
SET IDENTITY_INSERT Usuario ON;
-- EmailVerificado=1: son cuentas preexistentes, no tiene sentido bloquearlas
-- retroactivamente con una verificacion que no existia cuando se cargaron.
INSERT INTO Usuario (Id, Nombre, Apellido, Mail, Contraseña, FechaDeIngreso, IdRol, EmailVerificado) VALUES
(1, 'Supervisor', 'ResQ', 'resq.sanmiguel@gmail.com', 'DaVinci2026', '2025-01-15 08:00:00', 1, 1),
(2, 'Lourdes', 'Nunes', 'lourdesresq@gmail.com', 'DaVinci2025', '2025-02-15 08:00:00', 2, 1),
(3, 'Agustín', 'Bruno', 'agustinresq@gmail.com', 'DaVinci2024', '2025-02-15 08:00:00', 2, 1),
-- Un mail = una cuenta (el login busca por mail): el operador usa un alias con "+" que llega a la misma casilla.
(4, 'Gabriel', 'Cavasso', 'gabriel.cavasso@davinci.edu.ar', 'DaVinci2023', '2026-11-18 08:00:00', 1, 1),
(5, 'Gabriel', 'Cavasso (operador)', 'gabriel.cavasso+operador@davinci.edu.ar', 'DaVinci2022', '2026-11-18 08:00:00', 2, 1);
SET IDENTITY_INSERT Usuario OFF;

-- Criterios de evaluación por grupo (textos exactos provistos por el DDA)
SET IDENTITY_INSERT Criterio ON;

-- Grupo 1: Salud
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES
(1, 1, 'Antecedentes familiares de tentativas múltiples o suicidio consumado.'),
(2, 1, 'Bebé con síndrome de abstinencia neonatal.'),
(3, 1, 'Conductas autolesivas.'),
(4, 1, 'Consumo problemático de sustancias.'),
(5, 1, 'Desnutrición / Malnutrición.'),
(6, 1, 'Dificultades del desarrollo en las áreas de motricidad, el lenguaje, la constitución subjetiva y lo emocional.'),
(7, 1, 'Discontinuidad de tratamiento de salud mental.'),
(8, 1, 'Discontinuidad de tratamiento médico.'),
(9, 1, 'Embarazada con consumo problemático de sustancias.'),
(10, 1, 'Embarazo/maternidad adolescente.'),
(11, 1, 'Enfermedad de un familiar directo (física o psíquica).'),
(12, 1, 'Familiar/es directos con consumo problemático de sustancias.'),
(13, 1, 'Ideación suicida.'),
(14, 1, 'Intento de suicidio.'),
(15, 1, 'Necesidad de atención/tratamiento médico.'),
(16, 1, 'Necesidad de atención/tratamiento de salud mental.'),
(17, 1, 'Paternidad adolescente.'),
(18, 1, 'Tratamiento/internación en hospital de alta complejidad.'),
(19, 1, 'Trastornos de la alimentación.'),
(20, 1, 'Niño/a con conflictos etnoreligiosos.'),
(21, 1, 'SIN PROBLEMAS DE SALUD.');

-- Grupo 2: Educación
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES
(22, 2, 'Gran cantidad de inasistencias.'),
(23, 2, 'Necesidad de apoyo escolar.'),
(24, 2, 'Necesidad de capacitación para el trabajo e inclusión digital para la franja de 16-18 años.'),
(25, 2, 'Necesidad de inserción y/o reinserción en el sistema educativo.'),
(26, 2, 'Necesidad de realizar actividad cultural o deportiva.'),
(27, 2, 'Niña/o en edad escolar con alto grado de analfabetismo.'),
(28, 2, 'Riesgo de deserción escolar.'),
(29, 2, 'SIN PROBLEMAS EN EDUCACIÓN.');

-- Grupo 3: Violencias
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES
(30, 3, 'Ambiente hostil/violento en el hogar.'),
(31, 3, 'Comportamiento violento'),
(32, 3, 'Niña/o con manejo de arma blanca.'),
(33, 3, 'Noviazgo violento.'),
(34, 3, 'Posible víctima de ASI (Abuso Sexual Infantil) extrafamiliar.'),
(35, 3, 'Posible víctima de ASI (Abuso Sexual Infantil) intrafamiliar.'),
(36, 3, 'Posible víctima de ASI por redes sociales (grooming, sexting, exposición pornográfica, etc).'),
(37, 3, 'Víctima de bullying / ciberacoso.'),
(38, 3, 'Víctima de discriminación/violencia por identidad de género u orientación sexual.'),
(39, 3, 'Víctima de maltrato infantil.'),
(40, 3, 'Violencia de género en el ambiente familiar.'),
(41, 3, 'Amenaza de violencia extrema en la escuela.'),
(42, 3, 'Antecedentes de medida de abrigo.'),
(43, 3, 'Actualmente con medida de abrigo.'),
(44, 3, 'SIN PROBLEMAS DE VIOLENCIAS.');

-- Grupo 4: Vulnerabilidad social
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES
(45, 4, 'Abandono voluntario del hogar.'),
(46, 4, 'Adolescente en conflicto con la ley.'),
(47, 4, 'Adulta/o responsable analfabeta/o.'),
(48, 4, 'Adulta/o responsable sin registro de las necesidades de sus hijos.'),
(49, 4, 'Desalojo inminente.'),
(50, 4, 'Familiar/es directos con prisión domiciliaria/tobillera.'),
(51, 4, 'Familiar/es directos en situación de conflicto con la ley.'),
(52, 4, 'Niña/o sin DNI.'),
(53, 4, 'Niño/a realiza tareas de cuidado de niños o adultos mayores en forma intensiva.'),
(54, 4, 'Niño/a solo/a en la calle sin supervisión de un adulto/a.'),
(55, 4, 'Situación de calle.'),
(56, 4, 'Trabajo infantil-menor de 16 años.'),
(57, 4, 'Vivienda en condición de hacinamiento crítico (más de 3 personas por cuarto).'),
(58, 4, 'Vivienda inadecuada (inundable, piso de tierra, sin agua, etc).'),
(59, 4, 'Grupo familiar expulsivo y/o invalidante de las emociones del nnya.'),
(60, 4, 'Niño/a fue visto en la calle pidiendo.'),
(61, 4, 'SIN PROBLEMAS DE VULNERABILIDAD SOCIAL.');

-- Grupo 5: Discapacidad
INSERT INTO Criterio (Id, IdGrupo, Descripcion) VALUES
(62, 5, 'Necesidad de CUD (Certificado Único de Discapacidad).'),
(63, 5, 'Necesidad de proyecto de integración/acompañante.'),
(64, 5, 'Necesidad de realizar algún deporte actividad física/artística en un entorno inclusivo.'),
(65, 5, 'Presunción de discapacidad no diagnosticada.'),
(66, 5, 'SIN PROBLEMAS DE DISCAPACIDAD.');

SET IDENTITY_INSERT Criterio OFF;

PRINT 'Maestros de ResQ cargados: roles, estados, prioridades, entidades, grupos, criterios y usuarios';
PRINT 'Siguiente paso: INSERT_CASOS.sql';
