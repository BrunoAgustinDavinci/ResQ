# mobile — ResQ (APK)

Decisiones: APK que envuelve la web (Capacitor) apuntando a la app de Azure `resq-sanmiguel`. Sin API nueva.
Alcance móvil: login + notificaciones, lista de situaciones + detalle, editar y cambiar estado.
Fuera del celular (solo escritorio): Administración, Reportes, Casos externos, Entidades, mapa, formulario de caso nuevo.

## Hecho
- [x] Etapa 1: barra superior con hamburguesa y menú en cajón (< 768px); enlaces `solo-escritorio` ocultos.

## Pendiente
- [ ] Etapa 2: Situaciones en lista (tarjetas a una columna, buscador y filtros plegables, sin vista Mapa).
- [ ] Etapa 3: detalle del caso a pantalla completa (`modal-fullscreen-sm-down`), secciones apiladas, Guardar fijo abajo; estado, prioridad, responsable y comentarios.
- [ ] Etapa 4: login, código por mail y flujos de contraseña (tamaños de inputs, teclado).
- [ ] Etapa 5: proyecto Capacitor en `mobile/` (ícono isotipo, splash, barra de estado #17322F, botón atrás) + pasos para generar el APK. Requiere Node y Android SDK.
- [ ] La campana vive en el encabezado de Situaciones (`_Campana`); en otras pantallas no se ve en el celular. Evaluar subirla a la barra superior (hay IDs `contadorNotificaciones` que no se pueden duplicar).
- [ ] Opcional: push con la app cerrada (Firebase FCM). Hoy la campana consulta cada 20 s solo con la app abierta.
- [ ] Probar en celular real a 375, 414 y 768 px (lo hace el usuario).
