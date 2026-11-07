# Mensajes del sistema ResQ

Todos los textos que ve una persona, agrupados por pantalla, con el momento en que aparecen.
`{x}` marca un dato que se completa solo. Los avisos de éxito y error salen como tarjeta arriba a la derecha.

## 1. Inicio de sesión y cuenta

| Mensaje | Cuándo aparece |
|---|---|
| El email es obligatorio / Email inválido / La contraseña es obligatoria | Al ingresar con campos vacíos o con un email mal escrito |
| Email o contraseña incorrectos | Las credenciales no coinciden (cada intento fallido se cuenta) |
| Cuenta bloqueada por intentos fallidos. Prueba de nuevo en {n} minuto(s) o restablecer la contraseña. | La cuenta está bloqueada por demasiados intentos; ni se mira la contraseña |
| Cuenta sin verificar. Ingresar el código enviado por correo. | Login con una cuenta cuyo mail nunca se verificó |
| No se pudo enviar el código por correo. Revisar la configuración de envío o contactar al administrador. | Login correcto, pero falló el envío del código MFA por mail |
| Ingresar el código de 6 dígitos enviado por correo. Vence en {m:ss} | Pantalla del código MFA, con cuenta regresiva de 1 minuto |
| El código venció. Pedir uno nuevo con «Reenviar código». | La cuenta regresiva llegó a 0 (se deshabilita el botón de verificar) |
| Código incorrecto o expirado. | Se envía un código MFA o de verificación equivocado o vencido |
| Código reenviado al correo. | Se toca «Reenviar código» (MFA o verificación) y el mail sale bien |
| No pudimos reenviar(te) el código por correo. Contactar al administrador. | Se toca «Reenviar código» y falla el envío |
| No existe una cuenta con ese email. | Verificar o reenviar la verificación con un mail inexistente |
| Cuenta ya verificada. Se puede iniciar sesión. | Verificar una cuenta que ya estaba verificada |
| Cuenta verificada. Ya se puede iniciar sesión. | El código de verificación es correcto |
| El código es obligatorio / El código tiene 6 dígitos | Código vacío o con otra cantidad de dígitos |
| Si el email está registrado, se envió un código para restablecer la contraseña. | Pedido de «Olvidé mi contraseña» (el mismo texto exista o no el mail) |
| El código no es válido o ya venció. | Restablecer contraseña con un código incorrecto o vencido |
| Contraseña actualizada. Ya se puede iniciar sesión. | Contraseña restablecida |
| No se pudo cambiar la contraseña. | Falla al restablecer o al cambiar la contraseña obligatoria |
| Las contraseñas no coinciden | Contraseña y confirmación distintas |
| La contraseña tiene que tener al menos {n} caracteres. | Contraseña nueva demasiado corta |
| La contraseña no puede tener {n} o más caracteres iguales seguidos (por ejemplo 1111 o aaa). | Contraseña con repeticiones |
| La contraseña no puede tener {n} o más caracteres consecutivos (por ejemplo 1234 o abcd). | Contraseña con secuencias |
| Máximo 100 caracteres | Contraseña demasiado larga |
| Sin permisos para acceder a esta sección. Contactar al administrador si se considera un error. | Entrar a una pantalla que el rol no puede ver |

## 2. Perfil

| Mensaje | Cuándo aparece |
|---|---|
| El nombre / apellido / email es obligatorio · El email no tiene un formato válido | Guardar el perfil con datos faltantes o mal escritos |
| Formato no permitido. Formatos válidos: JPG, PNG, GIF o WEBP. | Foto de perfil con otro formato |
| La imagen supera los 2 MB. | Foto de perfil demasiado pesada |
| No se pudo guardar la imagen. | Error inesperado al guardar la foto |
| Debe quedar activo al menos un medio de aviso: mail o la aplicación. | Se desactivan los dos medios de aviso |
| No se pudo guardar el perfil. | Falla al guardar |
| Perfil actualizado. | Guardado correcto |
| Perfil actualizado. Al cambiar el email hay que volver a verificarlo. | Guardado correcto cambiando el mail |

## 3. Situaciones (tablero y detalle)

| Mensaje | Cuándo aparece |
|---|---|
| No hay situaciones para mostrar | Los filtros o la búsqueda no devuelven casos |
| Sin asignar | Tarjeta de un caso sin responsable |
| No se pudo abrir el detalle del caso. | Falla al cargar el detalle |
| Hay cambios sin guardar. ¿Cerrar igual? | Cerrar el detalle con cambios pendientes |
| Cambios guardados. | Se guarda el detalle |
| Revisar los campos marcados. | El servidor rechaza campos del detalle (cada campo muestra su motivo) |
| No se pudieron guardar los cambios. | Error inesperado al guardar el detalle |
| El caso no existe. | El caso se borró o el usuario no tiene permiso sobre él |
| No se pudo cambiar el estado del caso. | Falla al mover una tarjeta de columna |
| No se pudo asignar el responsable. | Falla al reasignar |
| El nombre del menor es obligatorio · El DNI es obligatorio · La fecha de nacimiento es obligatoria · El número es obligatorio · El código postal es obligatorio | Campos vacíos |
| El DNI debe tener 8 dígitos (con o sin puntos). | DNI mal escrito |
| Tiene que ser una fecha pasada, de un menor de 19 años. | Fecha de nacimiento futura o de un mayor |
| El número de calle debe ser numérico (o S/N). · Código postal inválido: 4 dígitos (1744) o CPA (B1744ABC). · Teléfono inválido… | Formato de número, código postal o teléfono |
| Elegir un estado · Elegir una prioridad | Estado o prioridad sin elegir |
| Máximo 100 / 4000 caracteres | Texto demasiado largo |
| La edad debe estar entre 0 y 18 años | Edad fuera de rango (edición completa) |
| Formulario actualizado correctamente | Se guarda la edición completa |
| Error al guardar los cambios. Intente nuevamente. | Falla al guardar la edición completa |

### Mapa y dirección

| Mensaje | Cuándo aparece |
|---|---|
| Elegir la calle de la lista para ubicarla con precisión. | Pista bajo la calle, sin elegir de la lista |
| Zona: {localidad, partido} · numeración {a} a {b} | Se eligió una calle de la lista |
| No hay calles con ese nombre. Se puede escribir igual. | La búsqueda de calles no encuentra nada |
| Cargar calle y número para ver la ubicación en el mapa. | Falta la calle o el número |
| Buscando ubicación… | Se está consultando el mapa |
| {dirección} (ubicación aproximada) | Solo se encontró un punto aproximado |
| No encontramos {calle} {altura} en el mapa. (En {zona} esa calle va del {a} al {b}.) | La dirección no existe en el mapa |
| No se pudo buscar la ubicación ahora. | Falla del servicio de mapas |
| Abrir en Google Maps | Enlace que aparece cuando hay una ubicación |

### Adjuntos

| Mensaje | Cuándo aparece |
|---|---|
| Sin archivos adjuntos. | El caso no tiene adjuntos |
| Archivo vacío. / El archivo está vacío. | Se sube un archivo de 0 bytes |
| El archivo supera el tamaño máximo de 5 MB. | Archivo demasiado grande |
| {n} archivo(s) listo(s) para subir al guardar. | Se eligieron archivos, todavía sin guardar |
| Sesión inválida. / Contraseña incorrecta. | Al desbloquear los adjuntos |
| Ingresar la contraseña. · No se pudo verificar la contraseña. | Al desbloquear los adjuntos |
| No se pudo guardar el archivo. · No se pudo eliminar el adjunto. · El adjunto no existe. | Fallas al subir o borrar |

### Comentarios

| Mensaje | Cuándo aparece |
|---|---|
| Sin guardar | Etiqueta de un comentario nuevo o editado hasta que se toca Guardar |
| El comentario no puede quedar vacío. | Se edita un comentario dejándolo en blanco |
| Solo quien escribió el comentario puede editarlo. · El comentario no existe. | Permisos o comentario borrado |

### Turnos

| Mensaje | Cuándo aparece |
|---|---|
| Sin turnos cargados. | El caso no tiene turnos |
| Ingresar la fecha y la hora del turno. | Se toca Agregar sin fecha |
| Nuevo, sin guardar | Turno agregado y todavía no guardado |
| Seleccionar un tipo de turno válido. · Estado de turno inválido. · La fecha y hora del turno son obligatorias. · El lugar o la nota son demasiado largos. · El turno no existe. | El servidor rechaza el turno |

### Grupo familiar

| Mensaje | Cuándo aparece |
|---|---|
| Sin casos familiares vinculados. | El caso no tiene grupo |
| Elegir un caso de la lista o escribir su número. | Se toca Vincular sin elegir |
| Casos vinculados. · Caso desvinculado. | Operación correcta |
| ¿Desvincular este caso del grupo familiar? | Confirmación al desvincular |
| Un caso no puede vincularse consigo mismo. · Alguno de los dos casos no existe. · El caso no tiene grupo familiar. · No se pudo vincular / desvincular. | Errores |

### Historial

| Mensaje | Cuándo aparece |
|---|---|
| Sin cambios registrados. | El caso no tiene historial |

## 4. Bandeja de situaciones (casos externos e importación)

| Mensaje | Cuándo aparece |
|---|---|
| No hay situaciones para revisar | No hay casos pendientes |
| Caso aceptado: se creó la situación #SIT-{n}. | Se acepta un caso |
| Caso devuelto. Aviso enviado por email a quien lo envió. | Se devuelve un caso con motivo |
| Indicar el motivo de la devolución. · El motivo no puede superar los {n} caracteres. | Devolver sin motivo o con motivo largo |
| Este caso ya fue revisado. · El caso no existe. | Otro revisor ya lo resolvió |
| Seleccionar una prioridad. · Seleccionar un responsable. · No hay un estado inicial configurado. | Aceptar con datos inválidos |
| Seleccionar un archivo Excel. · Leyendo el archivo... · No se pudo procesar el archivo. | Modal de importación |
| Se cargaron {n} caso(s) para revisar. (+ lista de filas que no se cargaron) | Importación terminada |
| No se seleccionó ningún archivo. · El archivo debe ser un Excel .xlsx… · El archivo supera el tamaño máximo de 5 MB. · No se pudo leer el archivo. Verificar que sea la hoja de respuestas del Google Form. | Archivo inválido |
| El archivo no tiene ningún caso cargado. · El archivo está vacío. | Excel sin filas |
| Falta el nombre del menor / el DNI / el nombre, correo o teléfono del solicitante · …supera los 100 caracteres · El correo del solicitante no es válido · La fecha de nacimiento es futura · La persona debe ser menor de 19 años · Falta la fecha de nacimiento o no se entiende | Errores por fila del Excel (esa fila no se carga) |
| El área "{x}" no coincide con ninguna entidad y no hay una entidad genérica. | Fila con un área desconocida |
| Criterio no reconocido: "{x}". | Aviso (no bloquea) |
| Hay otro pedido pendiente con este mismo DNI. · Ya existe un caso con este DNI (#SIT-{n}). | Avisos al revisar |

## 5. Formulario público (/CasoExterno)

| Mensaje | Cuándo aparece |
|---|---|
| Tu nombre / email / teléfono es obligatorio · Email inválido | Campos del solicitante |
| El nombre del menor, DNI, fecha de nacimiento, número y código postal son obligatorios | Campos del menor |
| Seleccionar la institución que solicita | Sin institución |
| Pedido recibido · Gracias por la información. | Pantalla final. También se muestra aunque el pedido se descarte por spam o por límite de envíos |
| No se pudo enviar el pedido. | Falla al guardar |

## 6. Administración

| Mensaje | Cuándo aparece |
|---|---|
| Usuario creado. Se envió un código de verificación a {mail}. | Alta de usuario |
| Usuario actualizado correctamente · Usuario eliminado | Edición o baja de usuario |
| No se puede eliminar: el usuario tiene actividad registrada… | Baja de un usuario con casos, historial o inicios de sesión |
| Ese email ya está usado por otra cuenta. · No se encontró el usuario. | Mail repetido o usuario inexistente |
| Entidad creada correctamente · actualizada correctamente · eliminada | ABM de entidades |
| Prioridad / Grupo / Criterio guardado. · …eliminado. | ABM de cada tabla |
| No se puede eliminar "{x}": tiene {n} caso(s) en ese estado / asociado(s) / criterio(s). | Baja con datos asociados |
| Es el único estado inicial: marcar otro antes de eliminarlo. · Tiene que haber un estado inicial: marcar otro antes de sacarle la marca a este. | Reglas del estado inicial |
| Para la transición automática hace falta elegir los días y el estado destino, los dos. · …al menos 1. · El estado destino no puede ser el mismo estado. · …no existe. | Reglas de transición automática |
| Seleccionar un grupo de evaluación. · El estado / prioridad / grupo / criterio no existe. | Otros errores |
| ¿Eliminar a / el estado / la prioridad / el grupo / este criterio…? | Confirmación antes de borrar |
| Tiene que ser una dirección web completa (https://...) | Sitio web de una entidad mal escrito |

## 7. Notificaciones (campanita y mail)

| Mensaje | Cuándo aparece |
|---|---|
| No tienes notificaciones. | La campanita está vacía |
| {quien} pasó el caso #SIT-{n} a {estado} | Cambian el estado de un caso tuyo |
| {quien} te asignó el caso #SIT-{n} | Te asignan un caso |
| {quien} comentó en el caso #SIT-{n} | Comentan en un caso tuyo |
| Turno {tipo} el {dd/MM} a las {HH:mm} — caso #SIT-{n} | Recordatorio automático antes de un turno |
| Llegó un caso externo para revisar | Entra un pedido por el formulario público (a admin y supervisores) |
| Se cargó 1 caso importado para revisar / Se cargaron {n} casos importados para revisar | Se importa un Excel |

## 8. Mails

| Asunto | Cuándo se envía |
|---|---|
| Código de verificación — ResQ (expira en 24 horas) | Alta de usuario o reenvío de verificación |
| Código de acceso MFA — ResQ (expira en 1 minuto) | Cada inicio de sesión |
| Restablecer contraseña — ResQ (vence en 1 hora, un solo uso) | «Olvidé mi contraseña» |
| Novedad en ResQ (con enlace para desactivar estos avisos) | Cada notificación con aviso por mail activado |
| El caso fue tomado por la Dirección de Articulación de San Miguel | Se acepta un caso del formulario público |
| El caso fue devuelto — Dirección de Articulación de San Miguel (con el motivo) | Se devuelve un caso del formulario público |

## 9. Reportes y otros textos vacíos

| Mensaje | Cuándo aparece |
|---|---|
| Sin datos para mostrar. · No hay datos en los últimos 6 meses. | Un gráfico o tabla sin información |
| No hay entidades cargadas. | Pantalla de Entidades sin registros |
| Sin resultados | El buscador del menú superior no encuentra casos |
