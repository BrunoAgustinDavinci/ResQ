# ResQ

Sistema de gestión de situaciones de vulnerabilidad infantil para la Dirección de
Derechos de la Adolescencia (DDA) del Municipio de San Miguel, Buenos Aires.

Trabajo de tesis.

---

## Qué resuelve

La DDA recibe reportes de situaciones de vulnerabilidad de niños, niñas y
adolescentes desde escuelas, hospitales, juzgados y otras instituciones. Antes
de ResQ ese seguimiento se hacía en planillas sueltas, sin trazabilidad de quién
modificó qué ni un panorama agregado del estado de los casos.

ResQ centraliza el circuito completo:

- **Ingreso** de la situación mediante un formulario con criterios de evaluación
  agrupados (vulnerabilidad familiar, salud, escolaridad, etc.).
- **Seguimiento** en un tablero Kanban por estado, con asignación de responsable.
- **Trazabilidad**: cada cambio queda registrado con autor y fecha.
- **Reportes** filtrables y exportables para informes de gestión.
- **Carga masiva** desde una plantilla Excel, para instituciones sin acceso al sistema.

---

## Stack

| Componente | Tecnología |
|---|---|
| Framework | ASP.NET Core MVC 8.0 |
| ORM | Entity Framework Core 8.0 |
| Base de datos | SQL Server (Express) |
| Front-end | Razor Views, Bootstrap 5.3, SortableJS |
| Autenticación | Cookie Authentication + BCrypt + MFA por correo |
| Tests | xUnit + EF Core InMemory |
| Exportación | ClosedXML (Excel), QuestPDF (PDF) |

---

## Arquitectura

El proyecto sigue una arquitectura en capas. La dirección de las dependencias
apunta siempre hacia adentro: `Domain` no conoce a nadie, y `Web` no accede a la
base sin pasar por `Application`.

```mermaid
graph TD
    Web["ResQ.Web — Controllers, Views, ViewModels"]
    App["ResQ.Application — Services, DTOs, Interfaces"]
    Infra["ResQ.Infrastructure — DbContext, Configurations, Repositories"]
    Dom["ResQ.Domain — Entities, constantes del dominio"]

    Web --> App
    App --> Infra
    App --> Dom
    Infra --> Dom

    style Dom fill:#e8f5e9,stroke:#2e7d32
    style App fill:#e3f2fd,stroke:#1565c0
    style Infra fill:#fff3e0,stroke:#e65100
    style Web fill:#f3e5f5,stroke:#6a1b9a
```

### Responsabilidad de cada capa

- **Domain** — Entidades y constantes del negocio. Sin dependencias externas.
- **Infrastructure** — Acceso a datos: `ResQDbContext`, configuraciones de EF y
  repositorios genéricos.
- **Application** — Lógica de negocio en servicios (`FormularioService`,
  `ReporteService`, `EncryptionService`, `ImportacionService`, …). Es donde vive
  todo lo que no es ni presentación ni persistencia.
- **Web** — Controllers delgados, vistas Razor y ViewModels. Su trabajo es mapear
  entre HTTP y los servicios.

---

## Modelo de datos

```mermaid
erDiagram
    Rol ||--o{ Usuario : tiene
    Usuario ||--o{ Formulario : "es responsable de"
    Usuario ||--o{ Historial : registra
    Usuario ||--o{ LogSistema : genera
    Usuario ||--o{ TokenAutenticacion : posee

    Entidad   ||--o{ Formulario : reporta
    Estado    ||--o{ Formulario : clasifica
    Prioridad ||--o{ Formulario : clasifica

    Grupo    ||--o{ Criterio : agrupa
    Criterio ||--o{ FormularioCriterio : ""
    Formulario ||--o{ FormularioCriterio : ""

    Formulario ||--o{ Adjunto : tiene
    Formulario ||--o{ Historial : tiene
    Historial  ||--o{ HistorialDetalle : detalla

    Formulario {
        int Id PK
        string NombreMenor "encriptado"
        string DNI "encriptado"
        string Calle "encriptado"
        string Altura "encriptado"
        string CodigoPostal "encriptado"
        string NombreSolicitante "encriptado"
        string MailSolicitante "encriptado"
        string TelefonoSolicitante "encriptado"
        date FechaNacimiento
        int Edad
        datetime FechaCarga
        int EntidadId FK
        int IdEstado FK
        int IdUsuarioResponsable FK
        int IdPrioridad FK
    }

    Usuario {
        int Id PK
        string Nombre
        string Apellido
        string Mail
        string Contraseña "hash BCrypt"
        bool EmailVerificado
        int IdRol FK
    }

    HistorialDetalle {
        int Id PK
        int IdHistorial FK
        string CampoModificado
        string ValorAnterior "redactado si es sensible"
        string ValorNuevo "redactado si es sensible"
    }
```

### Convención de nombres de claves foráneas

El modelo nombra las FK como `IdUsuario`, `IdFormulario`, `IdGrupo`. La
convención de EF Core espera lo contrario (`UsuarioId`, `FormularioId`), así que
**toda relación debe mapearse explícitamente** en `ResQDbContext.OnModelCreating`
o en una clase de configuración.

Si se agrega una entidad nueva y se omite ese mapeo, EF no falla al compilar: crea
en silencio una columna sombra que no existe en la base, y recién revienta en
tiempo de ejecución con `Invalid column name 'UsuarioId'`.

---

## Flujo de autenticación

```mermaid
sequenceDiagram
    actor U as Usuaria
    participant L as Login
    participant S as UsuarioService
    participant M as MFA
    participant H as Tablero

    U->>L: email + contraseña
    L->>S: ValidateCredentialsAsync
    alt credenciales inválidas
        S-->>U: "Email o contraseña incorrectos"
    else cuenta sin verificar
        S-->>U: redirige a /Account/Verificar
    else credenciales válidas
        L->>M: genera código de 6 dígitos (vence en 10 min)
        M-->>U: envía el código por correo
        U->>M: ingresa el código
        M->>H: crea la cookie de sesión (7 días)
        M->>M: registra el login en LogSistema
    end
```

---

## Instalación

### Requisitos

- .NET SDK 8.0 o superior
- SQL Server (Express alcanza)
- `sqlcmd` (viene con las Client Tools de SQL Server)

### 1. Clonar y restaurar

```bash
git clone https://github.com/BrunoAgustinDavinci/ResQ.git
cd ResQ
dotnet restore
```

### 2. Crear la base de datos

> [!IMPORTANT]
> Los scripts están en UTF-8 y contienen la columna `Contraseña`, con eñe.
> `sqlcmd` los lee como ANSI si no se le indica el codepage, y termina creando
> una columna llamada `ContraseÃ±a`: el esquema queda corrupto **sin mostrar
> ningún error** y la aplicación falla al consultar usuarios.
> Por eso el `-f 65001` no es opcional.

```bash
sqlcmd -S "TU-SERVIDOR\SQLEXPRESS" -E -f 65001 -i CreateResQ.sql
sqlcmd -S "TU-SERVIDOR\SQLEXPRESS" -E -d ResQ -f 65001 -i INSERT_RESQ.sql
sqlcmd -S "TU-SERVIDOR\SQLEXPRESS" -E -d ResQ -f 65001 -i INSERT_CASOS.sql
```

Verificación rápida de que el esquema quedó bien:

```bash
sqlcmd -S "TU-SERVIDOR\SQLEXPRESS" -E -d ResQ -f 65001 -Q "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Usuario' AND ORDINAL_POSITION=5"
```

Debe devolver exactamente `Contraseña`. Desde SSMS o Visual Studio el problema no
aparece, porque respetan la codificación del archivo.

### 3. Configurar la cadena de conexión

Editar `src/ResQ.Web/appsettings.json` y apuntar `DefaultConnection` a tu servidor.

### 4. Configurar la clave de encriptación

Los campos sensibles se guardan encriptados con AES-256. La clave **nunca** va en
`appsettings.json`, porque ese archivo está versionado. Se carga con User Secrets,
que la guarda en el perfil del usuario, fuera del repositorio:

```bash
dotnet user-secrets set "Encryption:Key" "una-clave-de-32-caracteres-aca" --project src/ResQ.Web
```

Si falta, la aplicación no arranca y lo dice explícitamente. Es preferible a
levantar con una clave vacía y escribir datos mal protegidos.

En producción se define como variable de entorno `Encryption__Key`.

> [!WARNING]
> Si se pierde la clave, los datos encriptados son irrecuperables. Un backup de
> la base sin la clave no sirve para nada.

### 5. Configurar el envío de correo (opcional en desarrollo)

```bash
dotnet user-secrets set "SmtpSettings:UserName" "tu-correo@gmail.com" --project src/ResQ.Web
dotnet user-secrets set "SmtpSettings:Password" "tu-app-password" --project src/ResQ.Web
```

Sin SMTP configurado el sistema sigue siendo usable en desarrollo: la pantalla de
MFA muestra el código directamente, con un cartel que aclara que es modo
desarrollo. Ese bloque no aparece fuera de `Development`.

### 6. Ejecutar

```bash
dotnet run --project src/ResQ.Web
```

La aplicación queda en `https://localhost:7001`.

---

## Usuarios de prueba

Los datos semilla de `INSERT_RESQ.sql` incluyen cinco usuarias. Las contraseñas están
en texto plano a propósito, para poder entrar durante el desarrollo:
`ValidateCredentialsAsync` detecta si la contraseña guardada es un hash BCrypt
(empieza con `$2`) y, si no lo es, compara en texto plano.

| Email | Rol |
|---|---|
| `lfernandez@resq.org` | Administrador |
| `mgonzalez@resq.org` | Supervisor |
| `jperez@resq.org` | Operador |

Los usuarios creados desde la aplicación **sí** guardan la contraseña hasheada
con BCrypt.

---

## Tests

```bash
dotnet test
```

78 tests que cubren la lógica de negocio: encriptación, autenticación y MFA,
formularios, reportes con filtros, y exportación e importación de Excel.

Corren contra el proveedor InMemory de EF Core, sin necesidad de una base real.

> [!NOTE]
> El proveedor InMemory descarta de un `Include()` cualquier fila cuya clave
> foránea requerida no resuelva, a diferencia de SQL Server, que deja la
> navegación en `null`. Al escribir tests sobre `Formulario` hay que sembrar
> primero `Estado`, `Prioridad`, `Usuario` y `Entidad`, o las consultas
> devuelven vacío sin explicar por qué.

---

## Decisiones de manejo de datos sensibles

El sistema trabaja con datos de niños, niñas y adolescentes en situación de
vulnerabilidad. Las siguientes decisiones responden a eso:

- **Encriptación en reposo.** Nombre, DNI, domicilio y datos de contacto se
  guardan encriptados con AES-256-CBC en la capa de aplicación (no en el motor),
  lo que mantiene la portabilidad entre motores de base de datos.

- **Historial redactado.** Cuando se edita un caso, el historial registra *qué*
  campo cambió, pero los valores de los campos sensibles se guardan como
  `(dato sensible)`. Guardarlos en claro habría anulado la encriptación por otra
  puerta: cualquiera con acceso al historial vería el DNI sin desencriptar nada.

- **Exportaciones sin datos personales.** Los archivos Excel y PDF que genera
  Reportes contienen únicamente estadísticas agregadas. Un archivo exportado deja
  de estar protegido por la encriptación y los permisos del sistema: se manda por
  correo, queda en la carpeta de Descargas, se comparte por mensajería.

- **Borrado con trazabilidad.** No se puede eliminar un usuario con actividad
  registrada (casos asignados, inicios de sesión, historial). Se muestra un
  mensaje explicando el motivo, en lugar de destruir el rastro de auditoría.

- **Filtrado en memoria.** El filtro de zona en Reportes se resuelve en memoria y
  no en SQL, porque el código postal está encriptado y el motor no puede
  compararlo. Es una consecuencia deliberada de la decisión anterior.

---

## Estructura del repositorio

```
ResQ/
├── src/
│   ├── ResQ.Domain/           Entidades y constantes del dominio
│   ├── ResQ.Infrastructure/   DbContext, configuraciones de EF, repositorios
│   ├── ResQ.Application/      Servicios, DTOs e interfaces
│   └── ResQ.Web/              Controllers, Views y ViewModels
├── tests/
│   └── ResQ.Tests/            Tests unitarios y de integración
├── CreateResQ.sql             Esquema de la base
├── INSERT_RESQ.sql            Datos semilla: maestros y usuarias
├── INSERT_CASOS.sql           Datos semilla: casos de ejemplo
└── ResQ.sln
```
