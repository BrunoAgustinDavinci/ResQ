# ResQ

Sistema de gestión de situaciones de vulnerabilidad infantil para la Dirección de
Articulación de San Miguel (Municipio de San Miguel, Buenos Aires).

Trabajo de tesis.

---

## Qué resuelve

La Dirección recibe reportes de situaciones de vulnerabilidad de niños, niñas y
adolescentes desde escuelas, hospitales, juzgados y otras instituciones. Antes
de ResQ ese seguimiento se hacía en planillas sueltas, sin trazabilidad de quién
modificó qué ni un panorama agregado del estado de los casos.

ResQ centraliza el circuito completo:

- **Ingreso** por un formulario público (con captcha) o por carga masiva desde
  Excel. Los pedidos llegan a una **Bandeja** donde el supervisor los revisa uno
  por uno, los acepta (con prioridad y responsable) o los rechaza con motivo.
- **Seguimiento** en un tablero por estado (En Progreso, Demorado, Terminado,
  Archivado), con vista de mapa. Los casos sin responsable van a una columna
  aparte, "Sin asignación", que solo ve el supervisor.
- **Trazabilidad**: cada cambio queda registrado con autor y fecha. Los comentarios,
  adjuntos y turnos de cada caso viven en su detalle.
- **Avisos**: notificaciones en la campana y por mail (asignaciones, cambios de
  estado, casos externos nuevos, turnos).
- **Reportes** con filtros de varias opciones (grupo, criterio, institución,
  responsable, estado, prioridad, zona, edad y fechas), gráficos por grupo de
  evaluación y exportación a Excel y PDF.
- **App móvil** (APK de Android) con lo esencial para el trabajo en calle.

### Roles

| | Supervisor | Operador |
|---|---|---|
| Ve | Todos los casos y todas las columnas (Archivado a pedido) | Solo sus casos; sin las columnas Terminado, Archivado y Sin asignación |
| Asigna y reasigna casos | Sí | No |
| Pasa un caso a Terminado | Sí | Sí, con confirmación (se avisa a los supervisores) |
| Archiva | Sí | No |
| Bandeja de pedidos, Reportes, Administración | Sí | No |

---

## Stack

| Componente | Tecnología |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10) |
| ORM | Entity Framework Core 10 |
| Base de datos | SQL Server (Express en desarrollo, Azure SQL en producción) |
| Front-end | Razor Views, Bootstrap 5.3, SortableJS |
| Autenticación | Cookie Authentication + BCrypt + MFA por correo (MailKit), una sesión activa por usuario |
| Tests | xUnit + EF Core InMemory |
| Exportación | ClosedXML (Excel), QuestPDF (PDF) |
| App móvil | Capacitor (APK de Android que envuelve la web publicada; ver `mobile/README.md`) |
| Anti-spam (formulario público) | Cloudflare Turnstile + honeypot + límite de envíos por IP y mail |

---

## Acceso

La aplicación está publicada en:
https://resq-sanmiguel-cwbnhsd7e9f8fjhw.chilecentral-01.azurewebsites.net

Al iniciar sesión, el sistema envía por mail un código de verificación de 6 dígitos
(vence en 10 minutos). Las cuentas nuevas reciben un único código por mail, que
verifica el correo y lleva a elegir la contraseña.

---

## Usuarios de prueba

Los datos semilla de `INSERT_RESQ.sql` incluyen cinco usuarios; los tres de abajo
usan la contraseña `123` (los otros dos son cuentas de Gabriel Cavasso, supervisor
y operador). Están en texto plano a propósito, para poder entrar durante el desarrollo:
`ValidateCredentialsAsync` detecta si la contraseña guardada es un hash BCrypt
(empieza con `$2`) y, si no lo es, compara en texto plano.

| Email | Rol |
|---|---|
| `resq.sanmiguel@gmail.com` | Supervisor |
| `lourdesresq@gmail.com` | Operador (Lourdes Nunes) |
| `agustinresq@gmail.com` | Operador (Agustín Bruno) |

Los usuarios creados desde la aplicación **sí** guardan la contraseña hasheada
con BCrypt.

---

## App móvil (APK)

La app de Android es un contenedor (Capacitor) que abre la web publicada en Azure
a pantalla completa: no tiene lógica propia, así que un cambio en la web llega al
celular sin generar otro APK. En el celular se muestran solo Situaciones (lista
compacta con filtros y detalle), Entidades y Ajustes de mi cuenta; el resto de
las pantallas están bloqueadas. Cerrar la app cierra la sesión.

Pasos para generar el APK y limitaciones: [mobile/README.md](mobile/README.md).

---

## Tests

```bash
dotnet test
```

Tests que cubren la lógica de negocio: encriptación, autenticación y MFA,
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
├── INSERT_RESQ.sql            Datos semilla: maestros y usuarios
├── INSERT_CASOS.sql           Datos semilla: casos de ejemplo
├── mobile/                    Proyecto Capacitor para generar el APK
└── ResQ.sln
```
