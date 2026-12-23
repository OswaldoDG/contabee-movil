---
paths:
  - ".github/**"
  - "scripts/**"
  - "global.json"
  - "**/packages*.lock.json"
---

# Compilación en GitHub y publicación

- La única entrada manual es `mobile-release.yml`. `build-android.yml` y `build-ios.yml` son internos. Un push no compila ni publica nada.
- Operaciones: `build` (solo genera), `build-upload` (sube sin publicar), `validate-existing`, `submit-existing` y `full-release`. Las que envían a revisión piden escribir `PUBLICAR`.
- Nunca lances una operación que suba o envíe a revisión sin que Beto lo pida.
- Cada subida necesita `ApplicationVersion` nuevo; Apple exige además un `ApplicationDisplayVersion` mayor que el último aprobado.

## SDK y lock files

- `global.json` fija el SDK con `rollForward: disable`. No lo relajes: un parche del SDK cambia dependencias implícitas y `restore --locked-mode` falla con `NU1004`.
- Hay un lock file por plataforma (`packages.android.lock.json`, `packages.ios.lock.json`) y otro general. Al cambiar un paquete o el SDK, regenera los tres.

## Scripts

- `altool` puede terminar con código 0 aunque Apple rechace el archivo. El script revisa el texto de salida; conserva esa validación.
- Las firmas y claves llegan por secretos de GitHub. Ningún archivo de firma entra al repositorio.
