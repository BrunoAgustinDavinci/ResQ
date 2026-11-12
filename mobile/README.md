# ResQ — APK (Capacitor)

El APK abre la web de Azure en pantalla completa. No tiene lógica propia: todo lo que se ve sale del sitio,
así que un cambio en la web llega al celular sin generar otro APK.

Requisitos: Node 20+, Android Studio (trae el JDK 21 y el SDK que usa Capacitor 7).

## Generar el APK (una vez)
```bash
cd mobile
npm install
npx cap add android
npx capacitor-assets generate --android
npx cap sync android
npx cap open android
```
En Android Studio: **Build > Build Bundle(s) / APK(s) > Build APK(s)**. El archivo queda en
`mobile/android/app/build/outputs/apk/debug/app-debug.apk`; se copia al celular y se instala
(hay que permitir "instalar apps de origen desconocido").

## Cambiar la URL
Es `server.url` en `capacitor.config.json`. Después: `npx cap sync android` y volver a compilar.

## Ícono y splash
Salen de `assets/` (isotipo sobre verde #17322F). Para cambiarlos se reemplazan los PNG
(`icon-only`, `icon-foreground`, `icon-background` de 1024 px y `splash` de 2732 px) y se corre
`npx capacitor-assets generate --android`.

## Notas
- Las cookies de sesión y el login por código funcionan igual que en el navegador.
- La campana consulta cada 20 s solo con la app abierta; no hay push con la app cerrada.
- Para publicar en Play Store hay que firmar un release (keystore); el debug sirve para instalar a mano.
