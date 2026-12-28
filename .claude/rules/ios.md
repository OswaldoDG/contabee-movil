---
paths:
  - "ContaBeeMovil/Platforms/iOS/**"
  - "ContaBeeMovil/packages.ios.lock.json"
  - "ContaBeeShareExtension/**"
---

# iOS

No se puede compilar en Windows. Todo cambio aquí queda sin comprobar hasta compilarlo en Mac o en GitHub Actions: dilo al entregar.

- **Escenas:** la app usa `SceneDelegate` y `UIApplicationSceneManifest` en `Info.plist`. No los quites: con el SDK de iOS 27, el sistema cierra la app al arrancar sin ellos. Con Xcode 26 solo sale una advertencia, así que un build local no lo detecta.
- **Deep links y Share Extension** (`contabee://`) llegan por `SceneDelegate`: `WillConnect` en arranque en frío y `OpenUrl` en segundo plano. `AppDelegate.OpenUrl` ya no se llama.
- El workload de iOS y la versión de Xcode van juntos (`global.json` y `build-ios.yml`). Cambia los dos a la vez.
- La Share Extension hereda la versión desde `ContaBeeMovil.csproj`. No la fijes en su `Info.plist`.
- Orientación vertical en iPhone; en iPad queda libre a propósito.
- `MainDisplayInfo.Width` no es fiable aquí para calcular tamaños. Usa el ancho real del control con `SizeChanged`.
- Una `Image` con fuente asíncrona y `AspectFit` necesita un contenedor de tamaño fijo; si no, se colapsa.
