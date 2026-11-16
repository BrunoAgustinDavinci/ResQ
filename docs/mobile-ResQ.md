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

- [x] Rediseño móvil según "Nueva identidad": barra superior (marca, campana, cuenta), navegación inferior (Casos, Entidades), Situaciones en lista compacta (chips Mis casos / Críticos / +7 días, tabs por estado), Entidades con "Cómo llegar" y "Llamar".
- [x] Aviso en el ingreso cuando la sesión se cierra por un login en otro dispositivo (la campana lo detecta en ≤20 s).

- [x] Pantallas de escritorio bloqueadas en el APK (middleware por User-Agent `ResQApp`): vuelven al inicio con un aviso.

## Pendiente
- [ ] Del diseño móvil quedan fuera: chip "Con turno esta semana", secciones "Necesitan atención / Al día", deslizar fila para Turno/Estado, botón + Nueva situación, pantalla de Filtros y orden (se usa el panel de filtros actual), Reportes/Bandeja/Admin.
- [ ] Opcional: push con la app cerrada (Firebase FCM). Hoy la campana consulta cada 20 s solo con la app abierta.
- [ ] Probar en celular real a 375, 414 y 768 px (lo hace el usuario).
