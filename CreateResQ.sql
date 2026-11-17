-- =============================================
-- Script de Creación de Base de Datos ResQ
-- Fecha: Enero 2026
-- Proyecto: Tesis Académica
-- =============================================

USE master;
GO

-- Crear base de datos si no existe
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ResQ')
BEGIN
    CREATE DATABASE ResQ;
END
GO

USE ResQ;
GO

-- =============================================
-- TABLAS MAESTRAS (sin dependencias)
-- =============================================

-- Tabla: Rol
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Rol]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Rol](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Nombre] [nvarchar](50) NOT NULL,
        CONSTRAINT [PK_Rol] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Tabla: Estado
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Estado]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Estado](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Nombre] [nvarchar](50) NOT NULL,
        -- Orden de las columnas del tablero y colores de presentacion. Antes estaban
        -- hardcodeados por nombre en los controllers: renombrar un estado rompia los colores.
        [Orden] [int] NOT NULL DEFAULT 0,
        [ColorHex] [nvarchar](7) NOT NULL DEFAULT '#8A8178',
        [ColorBootstrap] [nvarchar](20) NOT NULL DEFAULT 'secondary',
        -- Semantica: con que estado nace un caso y cual lo da por cerrado.
        [EsInicial] [bit] NOT NULL DEFAULT 0,
        [EsFinal] [bit] NOT NULL DEFAULT 0,
        -- Archivado: estado que solo ve y usa el supervisor.
        [EsArchivo] [bit] NOT NULL DEFAULT 0,
        -- EST-AUTO: si un caso se queda tantos dias sin actividad en este
        -- estado, pasa solo al destino. Los dos van juntos (o los dos o ninguno).
        [DiasParaAutoTransicion] [int] NULL,
        [IdEstadoDestinoAutoTransicion] [int] NULL,
        CONSTRAINT [PK_Estado] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Estado_EstadoDestino] FOREIGN KEY([IdEstadoDestinoAutoTransicion])
            REFERENCES [dbo].[Estado] ([Id])
    );
END
GO

-- Tabla: Prioridad
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Prioridad]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Prioridad](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Nombre] [nvarchar](50) NOT NULL,
        [Descripcion] [nvarchar](255) NOT NULL,
        [Orden] [int] NOT NULL DEFAULT 0,
        [ColorBootstrap] [nvarchar](20) NOT NULL DEFAULT 'secondary',
        -- Marca las prioridades que cuentan como criticas en los reportes.
        [EsCritica] [bit] NOT NULL DEFAULT 0,
        CONSTRAINT [PK_Prioridad] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Tabla: Entidad
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Entidad]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Entidad](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Nombre] [nvarchar](100) NOT NULL,
        [Direccion] [nvarchar](100) NULL,
        [Telefono] [nvarchar](20) NULL,
        [Mail] [nvarchar](100) NULL,
        [SitioWeb] [nvarchar](255) NULL,
        [EsGenerica] [bit] NOT NULL,
        CONSTRAINT [PK_Entidad] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Tabla: Grupo
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Grupo]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Grupo](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Nombre] [nvarchar](100) NOT NULL,
        CONSTRAINT [PK_Grupo] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- =============================================
-- TABLAS CON DEPENDENCIAS NIVEL 1
-- =============================================

-- Tabla: Usuario
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Usuario]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Usuario](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [Nombre] [nvarchar](50) NOT NULL,
        [Apellido] [nvarchar](50) NOT NULL,
        [Mail] [nvarchar](100) NOT NULL,
        [Contraseña] [nvarchar](255) NOT NULL,
        [FechaDeIngreso] [datetime] NOT NULL,
        [IdRol] [int] NOT NULL,
        [EmailVerificado] [bit] NOT NULL DEFAULT 0,
        [Activo] [bit] NOT NULL DEFAULT 1,
        [FotoPerfil] [nvarchar](255) NULL,
        -- SEG-01: contraseñas erradas seguidas y hasta cuando queda bloqueada la cuenta.
        [IntentosFallidos] [int] NOT NULL DEFAULT 0,
        [BloqueadoHasta] [datetime] NULL,
        -- NOT-01: medios de aviso. Al menos uno queda siempre en 1.
        [NotificarPorMail] [bit] NOT NULL DEFAULT 1,
        [NotificarEnApp] [bit] NOT NULL DEFAULT 1,
        -- PWD-01: si lo creo un administrador, tiene que elegir su propia
        -- contraseña en el primer login (la que puso el admin es solo para el alta).
        [DebeCambiarContrasena] [bit] NOT NULL DEFAULT 0,
        CONSTRAINT [PK_Usuario] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Usuario_Rol] FOREIGN KEY([IdRol]) 
            REFERENCES [dbo].[Rol] ([Id])
    );
END
GO

-- Tabla: Criterio
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Criterio]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Criterio](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdGrupo] [int] NOT NULL,
        [Descripcion] [nvarchar](255) NOT NULL,
        CONSTRAINT [PK_Criterio] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Criterio_Grupo] FOREIGN KEY([IdGrupo]) 
            REFERENCES [dbo].[Grupo] ([Id])
    );
END
GO

-- Tabla: TokenAutenticacion
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TokenAutenticacion]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[TokenAutenticacion](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdUsuario] [int] NOT NULL,
        [Token] [nvarchar](255) NOT NULL,
        [TipoToken] [nvarchar](50) NOT NULL,
        [FechaGeneracion] [datetime] NOT NULL,
        [FechaExpiracion] [datetime] NULL,
        [EsValido] [bit] NOT NULL DEFAULT 1,
        CONSTRAINT [PK_TokenAutenticacion] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_TokenAutenticacion_Usuario] FOREIGN KEY([IdUsuario]) 
            REFERENCES [dbo].[Usuario] ([Id])
    );
END
GO

-- Tabla: LogSistema
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[LogSistema]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[LogSistema](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdUsuario] [int] NOT NULL,
        [Accion] [nvarchar](100) NOT NULL,
        [TablaAfectada] [nvarchar](100) NOT NULL,
        [Fecha] [datetime] NOT NULL DEFAULT GETDATE(),
        [Detalle] [nvarchar](max) NULL,
        CONSTRAINT [PK_LogSistema] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_LogSistema_Usuario] FOREIGN KEY([IdUsuario]) 
            REFERENCES [dbo].[Usuario] ([Id])
    );
END
GO

-- =============================================
-- TABLAS CON DEPENDENCIAS NIVEL 2
-- =============================================

-- Tabla: GrupoFamiliar
-- FAM-01: agrupa casos familiares (hermanos, mismo hogar). Se crea antes que
-- Formulario porque este la referencia.
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[GrupoFamiliar]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[GrupoFamiliar](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        CONSTRAINT [PK_GrupoFamiliar] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Tabla: Formulario
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Formulario]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Formulario](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        -- Campos encriptados con AES-256 en la capa de aplicacion (EncryptionService).
        -- Se declaran como nvarchar(max) porque almacenan un ciphertext en Base64
        -- cuyo largo depende del tamano de bloque del algoritmo, no del dato original.
        [NombreSolicitante] [nvarchar](max) NOT NULL,
        [MailSolicitante] [nvarchar](max) NOT NULL,
        [TelefonoSolicitante] [nvarchar](max) NOT NULL,
        [NombreMenor] [nvarchar](max) NULL,
        [DNI] [nvarchar](max) NULL,
        [FechaNacimiento] [date] NULL,
        [Edad] [int] NULL,
        [Calle] [nvarchar](max) NULL,
        [Altura] [nvarchar](max) NOT NULL,
        [CodigoPostal] [nvarchar](max) NOT NULL,
        [MesaArticulacion] [bit] NOT NULL DEFAULT 0,
        [Comentarios] [nvarchar](max) NULL,
        [FechaCarga] [datetime] NOT NULL DEFAULT GETDATE(),
        -- SEC-02: identificador no adivinable para la URL del detalle.
        [Codigo] [uniqueidentifier] NOT NULL DEFAULT NEWID(),
        -- MAPA-01: geocodificadas al guardar el caso. Null si no geocodifico.
        -- Cifrados con AES-256 en la capa de aplicacion, igual que la calle y el numero:
        -- en claro, la base mostraria donde vive cada caso.
        [Latitud] [nvarchar](max) NULL,
        [Longitud] [nvarchar](max) NULL,
        -- DIR-01: zona elegida en el buscador de direcciones y codigo de partido de Georef.
        [Localidad] [nvarchar](max) NULL,
        [IdDepartamentoGeoref] [nvarchar](max) NULL,
        [EntidadId] [int] NOT NULL,
        [IdEstado] [int] NOT NULL,
        [IdUsuarioResponsable] [int] NULL,  -- NULL = caso sin asignar
        [IdPrioridad] [int] NOT NULL,
        -- FAM-01: caso familiar (hermanos, mismo hogar). Null si no tiene.
        [IdGrupoFamiliar] [int] NULL,
        CONSTRAINT [PK_Formulario] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_Formulario_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [FK_Formulario_Entidad] FOREIGN KEY([EntidadId]) 
            REFERENCES [dbo].[Entidad] ([Id]),
        CONSTRAINT [FK_Formulario_Estado] FOREIGN KEY([IdEstado]) 
            REFERENCES [dbo].[Estado] ([Id]),
        CONSTRAINT [FK_Formulario_Usuario] FOREIGN KEY([IdUsuarioResponsable]) 
            REFERENCES [dbo].[Usuario] ([Id]),
        CONSTRAINT [FK_Formulario_Prioridad] FOREIGN KEY([IdPrioridad]) 
            REFERENCES [dbo].[Prioridad] ([Id]),
        CONSTRAINT [FK_Formulario_GrupoFamiliar] FOREIGN KEY([IdGrupoFamiliar])
            REFERENCES [dbo].[GrupoFamiliar] ([Id])
    );
END
GO

-- Tabla: FormularioExterno (FORM-EXT)
-- Staging de los casos mandados desde la pagina publica. Nunca escribe en
-- Formulario: un supervisor lo acepta (se crea el caso real) o lo rechaza.
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[FormularioExterno]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[FormularioExterno](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        -- Cifrados con AES-256 en la capa de aplicacion, igual que Formulario.
        [NombreSolicitante] [nvarchar](max) NOT NULL,
        [MailSolicitante] [nvarchar](max) NOT NULL,
        [TelefonoSolicitante] [nvarchar](max) NOT NULL,
        [NombreMenor] [nvarchar](max) NULL,
        [DNI] [nvarchar](max) NULL,
        [FechaNacimiento] [date] NULL,
        [Edad] [int] NULL,
        [Calle] [nvarchar](max) NULL,
        [Altura] [nvarchar](max) NOT NULL,
        [CodigoPostal] [nvarchar](max) NOT NULL,
        [MesaArticulacion] [bit] NOT NULL DEFAULT 0,
        [Comentarios] [nvarchar](max) NULL,
        [EntidadId] [int] NOT NULL,
        -- De donde vino: 'Formulario externo' o 'Importación' (Excel del Google Form).
        [Origen] [nvarchar](30) NOT NULL DEFAULT 'Formulario externo',
        -- Avisos de la carga (cifrados, uno por linea).
        [Avisos] [nvarchar](max) NULL,
        [Estado] [nvarchar](20) NOT NULL DEFAULT 'Pendiente',
        [MotivoRechazo] [nvarchar](500) NULL,
        [FechaEnvio] [datetime] NOT NULL DEFAULT GETDATE(),
        [FechaRevision] [datetime] NULL,
        [IdUsuarioRevisor] [int] NULL,
        [IdFormularioCreado] [int] NULL,
        CONSTRAINT [PK_FormularioExterno] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_FormularioExterno_Entidad] FOREIGN KEY([EntidadId])
            REFERENCES [dbo].[Entidad] ([Id]),
        CONSTRAINT [FK_FormularioExterno_Usuario] FOREIGN KEY([IdUsuarioRevisor])
            REFERENCES [dbo].[Usuario] ([Id]),
        CONSTRAINT [FK_FormularioExterno_Formulario] FOREIGN KEY([IdFormularioCreado])
            REFERENCES [dbo].[Formulario] ([Id])
    );
END
GO

-- Tabla: FormularioExternoCriterio
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[FormularioExternoCriterio]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[FormularioExternoCriterio](
        [IdFormularioExterno] [int] NOT NULL,
        [IdCriterio] [int] NOT NULL,
        CONSTRAINT [PK_FormularioExternoCriterio] PRIMARY KEY CLUSTERED ([IdFormularioExterno] ASC, [IdCriterio] ASC),
        CONSTRAINT [FK_FormularioExternoCriterio_FormularioExterno] FOREIGN KEY([IdFormularioExterno])
            REFERENCES [dbo].[FormularioExterno] ([Id]),
        CONSTRAINT [FK_FormularioExternoCriterio_Criterio] FOREIGN KEY([IdCriterio])
            REFERENCES [dbo].[Criterio] ([Id])
    );
END
GO

-- =============================================
-- TABLAS CON DEPENDENCIAS NIVEL 3
-- =============================================

-- Tabla: Adjunto
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Adjunto]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Adjunto](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdFormulario] [int] NOT NULL,
        [Nombre] [nvarchar](100) NOT NULL,
        [Ruta] [nvarchar](255) NOT NULL,
        CONSTRAINT [PK_Adjunto] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Adjunto_Formulario] FOREIGN KEY([IdFormulario]) 
            REFERENCES [dbo].[Formulario] ([Id])
    );
END
GO

-- Tabla: Historial
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Historial]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Historial](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdFormulario] [int] NOT NULL,
        [IdUsuario] [int] NOT NULL,
        [FechaCambio] [datetime] NOT NULL DEFAULT GETDATE(),
        [Comentario] [nvarchar](max) NULL,
        CONSTRAINT [PK_Historial] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Historial_Formulario] FOREIGN KEY([IdFormulario]) 
            REFERENCES [dbo].[Formulario] ([Id]),
        CONSTRAINT [FK_Historial_Usuario] FOREIGN KEY([IdUsuario]) 
            REFERENCES [dbo].[Usuario] ([Id])
    );
END
GO

-- Tabla: HistorialDetalle
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[HistorialDetalle]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[HistorialDetalle](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdHistorial] [int] NOT NULL,
        [CampoModificado] [nvarchar](100) NOT NULL,
        -- nvarchar(max): pueden guardar valores de campos encriptados.
        [ValorAnterior] [nvarchar](max) NULL,
        [ValorNuevo] [nvarchar](max) NULL,
        CONSTRAINT [PK_HistorialDetalle] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_HistorialDetalle_Historial] FOREIGN KEY([IdHistorial]) 
            REFERENCES [dbo].[Historial] ([Id])
    );
END
GO

-- Tabla: FormularioCriterio (Relación muchos a muchos)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[FormularioCriterio]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[FormularioCriterio](
        [IdFormulario] [int] NOT NULL,
        [IdCriterio] [int] NOT NULL,
        CONSTRAINT [PK_FormularioCriterio] PRIMARY KEY CLUSTERED ([IdFormulario] ASC, [IdCriterio] ASC),
        CONSTRAINT [FK_FormularioCriterio_Formulario] FOREIGN KEY([IdFormulario]) 
            REFERENCES [dbo].[Formulario] ([Id]),
        CONSTRAINT [FK_FormularioCriterio_Criterio] FOREIGN KEY([IdCriterio]) 
            REFERENCES [dbo].[Criterio] ([Id])
    );
END
GO

-- Tabla: Comentario
-- Comentarios tipo foro sobre un caso. Texto encriptado en la aplicacion
-- (puede nombrar al menor o a su familia), por eso nvarchar(max).
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Comentario]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Comentario](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdFormulario] [int] NOT NULL,
        [IdUsuario] [int] NOT NULL,
        [Texto] [nvarchar](max) NOT NULL,
        [FechaCreacion] [datetime] NOT NULL DEFAULT GETDATE(),
        [FechaEdicion] [datetime] NULL,
        CONSTRAINT [PK_Comentario] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Comentario_Formulario] FOREIGN KEY([IdFormulario])
            REFERENCES [dbo].[Formulario] ([Id]),
        CONSTRAINT [FK_Comentario_Usuario] FOREIGN KEY([IdUsuario])
            REFERENCES [dbo].[Usuario] ([Id])
    );
END
GO

-- Tabla: Turno
-- CAL-01: recordatorio interno de un turno vinculado a un caso.
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Turno]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Turno](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdFormulario] [int] NOT NULL,
        [IdUsuario] [int] NOT NULL,
        [Tipo] [nvarchar](30) NOT NULL,
        [FechaHora] [datetime] NOT NULL,
        [Lugar] [nvarchar](150) NULL,
        -- Cifrada en la aplicacion (SEG-06): el largo lo define el ciphertext.
        [Nota] [nvarchar](max) NULL,
        [Estado] [nvarchar](20) NOT NULL DEFAULT 'Pendiente',
        [RecordatorioEnviado] [datetime] NULL,
        CONSTRAINT [PK_Turno] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Turno_Formulario] FOREIGN KEY([IdFormulario])
            REFERENCES [dbo].[Formulario] ([Id]),
        CONSTRAINT [FK_Turno_Usuario] FOREIGN KEY([IdUsuario])
            REFERENCES [dbo].[Usuario] ([Id])
    );
END
GO

-- Tabla: Notificacion
-- NOT-01: es a la vez lo que muestra la campanita y la cola de mails pendientes.
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Notificacion]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Notificacion](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [IdUsuario] [int] NOT NULL,
        [IdActor] [int] NULL,
        [Tipo] [nvarchar](30) NOT NULL,
        [Texto] [nvarchar](300) NOT NULL,
        [Link] [nvarchar](255) NULL,
        [Fecha] [datetime] NOT NULL DEFAULT GETDATE(),
        [Leida] [bit] NOT NULL DEFAULT 0,
        [MostrarEnApp] [bit] NOT NULL DEFAULT 1,
        [RequiereMail] [bit] NOT NULL DEFAULT 0,
        [MailEnviado] [datetime] NULL,
        CONSTRAINT [PK_Notificacion] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Notificacion_Usuario] FOREIGN KEY([IdUsuario])
            REFERENCES [dbo].[Usuario] ([Id])
    );
END
GO


GO