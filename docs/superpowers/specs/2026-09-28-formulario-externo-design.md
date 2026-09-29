# FORM-EXT: Formulario externo de casos

## Contexto y objetivo

Hoy solo un usuario logueado (Operador/Supervisor/Administrador) puede dar de
alta un caso en ResQ. Este subsistema agrega una vía pública, sin login, para
que terceros (escuelas, entidades, vecinos) reporten una situación. El caso
no entra directo al sistema: queda pendiente en una bandeja hasta que un
Supervisor o Administrador lo acepte (se convierte en un `Formulario` real) o
lo rechace (con motivo, que se le devuelve por mail a quien lo mandó).

## Decisión de arquitectura

Vive **dentro de `ResQ.Web`**, no en un proyecto/sitio separado: se agregan
rutas nuevas marcadas `[AllowAnonymous]`, sin tocar ninguna ruta existente
(la autorización en ASP.NET Core se evalúa por acción, no por proceso, así
que esto no debilita nada de lo ya protegido). Un sitio separado no elimina
el riesgo real de un endpoint público — solo agrega una capa de red/API que
hay que asegurar aparte — y para una tesis de un solo desarrollador duplicar
hosting, CORS y autenticación de una API no se justifica.

La mitigación real del riesgo de aceptar datos no confiables es de diseño de
datos, no de despliegue: lo público **nunca escribe en `Formulario` ni en
ninguna tabla que ya use el sistema**. Escribe en una tabla de staging nueva
(`FormularioExterno`), completamente separada. Un envío malicioso, corrupto o
un bug en el controller público como mucho genera basura en esa tabla, que un
Supervisor descarta con "Rechazar" — nunca puede tocar un caso real ni ningún
otro dato.

## Modelo de datos

Tabla nueva `FormularioExterno` (staging), con los mismos campos del alta
interna **menos Prioridad** (la fija el Supervisor recién al aceptar, no
tiene sentido que la decida quien reporta):

```
FormularioExterno
- Id
- NombreSolicitante, MailSolicitante (obligatorio), TelefonoSolicitante
- NombreMenor, DNI, FechaNacimiento, Edad
- Calle, Altura, CodigoPostal
- EntidadId (FK -> Entidad)
- Comentarios (descripción libre de la situación)
- Estado: enum/string "Pendiente" | "Aceptado" | "Rechazado"
- MotivoRechazo (nullable, obligatorio solo si Estado = Rechazado)
- FechaEnvio
- FechaRevision (nullable), IdUsuarioRevisor (nullable, FK -> Usuario)
- IdFormularioCreado (nullable, FK -> Formulario; se completa al aceptar)
```

Tabla puente `FormularioExternoCriterio` (Id/IdFormularioExterno/IdCriterio),
análoga a `FormularioCriterio`.

Los mismos campos que hoy se cifran en `Formulario` (NombreSolicitante,
MailSolicitante, TelefonoSolicitante, NombreMenor, DNI, Calle, Altura,
CodigoPostal, Comentarios) se cifran igual acá, reusando `EncryptionService`
(consistente con SEG-06: no puede haber una tabla nueva con datos sensibles
en claro mientras el resto del sistema los cifra).

No se agregan FKs `NOT NULL` hacia `Estado`/`Prioridad`/`Usuario` responsable:
por eso no se reusa `Formulario` con un flag "es externo, todavía sin
completar" — esos campos son obligatorios ahí y forzar un placeholder sería
un hack (y ya sabemos que el proveedor InMemory de EF Core descarta filas con
FKs requeridas sin fila real, nos mordió antes en este proyecto).

## Flujo público (sin login)

- `GET /CasoExterno/Nuevo`: formulario público. Mismos campos que el alta
  interna menos Prioridad; validación server-side con las mismas reglas
  (`ReglasFormulario`) que ya usa el alta interna, para no duplicar criterios
  de validación.
- `POST /CasoExterno/Nuevo`: guarda un `FormularioExterno` con
  `Estado = Pendiente`. Responde siempre con una pantalla de "recibido",
  exista o no un problema de fondo (ver anti-abuso).

**Anti-abuso** (sin dependencias ni cuentas externas nuevas):
- **Rate limit**: máximo 3 envíos por hora, contados por combinación
  IP + mail, guardado en `IMemoryCache` (alcanza para esta escala; no
  necesita Redis ni tabla nueva — es contador efímero, no auditoría).
  Al superarse, se muestra la misma pantalla de "recibido" sin guardar nada
  (no hay que confirmarle a quien abusa que fue bloqueado).
- **Honeypot**: un campo oculto por CSS (no por `display:none`, que algunos
  bots detectan) que un usuario real nunca completa. Si llega con valor, se
  descarta el envío en silencio y se responde igual "recibido".
- Token antifalsificación (`[ValidateAntiForgeryToken]`) igual que en el
  resto de los formularios POST del sistema.

## Bandeja interna y flujo de revisión

Pantalla nueva `[Authorize(Roles = "Supervisor,Administrador")]` (Operador no
la ve: no le corresponde decidir qué casos entran) que lista los
`FormularioExterno` en `Estado = Pendiente`.

- **Aceptar**: crea el `Formulario` real llamando al `FormularioService`
  existente (mismo método `CreateAsync` que usa el alta interna, para no
  duplicar la lógica de creación/cifrado/historial), con:
  - `IdEstado` = el `Estado` marcado `EsInicial = true`.
  - `IdPrioridad` = la más urgente configurada (`Orden` más bajo). Es un
    caso sin triar todavía: conviene arrancar sobre-marcado antes que
    perderlo de vista, y se corrige al toque desde el detalle si no
    corresponde.
  - `IdUsuarioResponsable` = el Supervisor/Administrador que aceptó.
  - El resto de los campos, copiados del `FormularioExterno`.
  Se marca el `FormularioExterno` como `Aceptado`, con `IdFormularioCreado`
  apuntando al nuevo caso. El caso queda como cualquier otro: se termina de
  ajustar (prioridad real, criterios adicionales, etc.) desde el detalle.
- **Rechazar**: pide un motivo obligatorio. Marca el `FormularioExterno`
  como `Rechazado` con ese motivo. No crea ningún `Formulario`.

## Avisos

- **Al llegar un pendiente nuevo**: notificación in-app a todos los
  Supervisores/Administradores (reusa `NotificacionService.NotificarAsync`,
  mismo mecanismo que NOT-01) **y** un mail (reusa
  `EmailService.EnviarAsync`) a cada uno.
- **Al aceptar o rechazar**: mail automático a `MailSolicitante` (reusa
  `EmailService.EnviarAsync`) confirmando el resultado; si fue rechazo,
  incluye el motivo. Si el envío de mail falla, se registra en el log pero
  no revierte la decisión ya tomada (mismo criterio que ya usa el sistema en
  altas de usuario y códigos MFA: la acción de negocio no depende de si el
  mail salió).

## Testing

- Unit tests de servicio: alta de `FormularioExterno`, aceptar (crea
  `Formulario` con los valores esperados y copia los datos), rechazar
  (exige motivo, no crea `Formulario`).
- Tests de controller público: rate limit (4to envío en la ventana no
  guarda nada), honeypot (campo lleno no guarda nada), validación
  server-side de campos obligatorios.
- Tests de autorización: Operador no puede ver ni operar la bandeja
  (403/404), Supervisor y Administrador sí.

## Fuera de alcance (no en esta iteración)

- Página de seguimiento por código para el externo (se decidió mail
  obligatorio en vez de esto).
- Adjuntar archivos desde el formulario público.
- Devolución con re-edición por parte del externo (un rechazo es definitivo;
  si quiere, vuelve a mandar un formulario nuevo).
