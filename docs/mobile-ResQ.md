# mobile — ResQ (APK)

Decisiones: APK que envuelve la web (Capacitor) apuntando a la app de Azure `resq-sanmiguel`. Sin API nueva.
Alcance móvil: login + notificaciones, lista de situaciones + detalle, editar y cambiar estado.
Fuera del celular (solo escritorio): Administración, Reportes, Casos externos, Entidades, mapa, formulario de caso nuevo.

## Hecho
- [x] Etapa 1: barra superior con hamburguesa y menú en cajón (< 768px); enlaces `solo-escritorio` ocultos.
- [x] Etapa 2: Situaciones en una columna, filtros plegados, sin Mapa en celular.
- [x] Etapa 3: detalle del caso a pantalla completa con Guardar fijo abajo.
- [x] Etapa 4: ingreso y flujos de contraseña compactos.
- [x] Etapa 5: proyecto `mobile/` (Capacitor) con config, ícono y splash. Pasos en `mobile/README.md`; falta correrlos en tu máquina.

## Pendiente
- [ ] La campana vive en el encabezado de Situaciones (`_Campana`); en otras pantallas no se ve en el celular. Evaluar subirla a la barra superior (hay IDs `contadorNotificaciones` que no se pueden duplicar).
- [ ] Opcional: push con la app cerrada (Firebase FCM). Hoy la campana consulta cada 20 s solo con la app abierta.
- [ ] Probar en celular real a 375, 414 y 768 px (lo hace el usuario).
