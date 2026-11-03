-- Deja 3 usuarios: Id 1 Administrador (vkrdiaphony), Id 2 Supervisor, Id 3 Operador (resq.sanmiguel).
-- Lo que apuntaba a los demas usuarios pasa al Operador (3), y al Administrador (1) si era el Id 6.
-- Las contraseñas de los Id 1 a 3 quedan como estaban.
BEGIN TRAN;

UPDATE Usuario SET Nombre = 'Admin',    Apellido = 'ResQ', Mail = 'vkrdiaphony@gmail.com',       EmailVerificado = 1 WHERE Id = 1;
UPDATE Usuario SET Nombre = 'Operador', Apellido = 'ResQ', Mail = 'resq.sanmiguel@gmail.com',    EmailVerificado = 1 WHERE Id = 3;

DELETE FROM TokenAutenticacion WHERE IdUsuario NOT IN (1, 2, 3);

UPDATE Formulario        SET IdUsuarioResponsable = CASE WHEN IdUsuarioResponsable = 6 THEN 1 ELSE 3 END WHERE IdUsuarioResponsable NOT IN (1, 2, 3);
UPDATE FormularioExterno SET IdUsuarioRevisor     = CASE WHEN IdUsuarioRevisor = 6 THEN 1 ELSE 3 END     WHERE IdUsuarioRevisor NOT IN (1, 2, 3);
UPDATE Historial         SET IdUsuario = CASE WHEN IdUsuario = 6 THEN 1 ELSE 3 END WHERE IdUsuario NOT IN (1, 2, 3);
UPDATE Comentario        SET IdUsuario = CASE WHEN IdUsuario = 6 THEN 1 ELSE 3 END WHERE IdUsuario NOT IN (1, 2, 3);
UPDATE Turno             SET IdUsuario = CASE WHEN IdUsuario = 6 THEN 1 ELSE 3 END WHERE IdUsuario NOT IN (1, 2, 3);
UPDATE Notificacion      SET IdUsuario = CASE WHEN IdUsuario = 6 THEN 1 ELSE 3 END WHERE IdUsuario NOT IN (1, 2, 3);
UPDATE LogSistema        SET IdUsuario = CASE WHEN IdUsuario = 6 THEN 1 ELSE 3 END WHERE IdUsuario NOT IN (1, 2, 3);

DELETE FROM Usuario WHERE Id NOT IN (1, 2, 3);

COMMIT;
SELECT Id, Nombre, Apellido, Mail, IdRol FROM Usuario;
