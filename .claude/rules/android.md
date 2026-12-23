---
paths:
  - "ContaBeeMovil/Platforms/Android/**"
  - "ContaBeeMovil/ContaBeeMovil.csproj"
  - "ContaBeeMovil/packages.android.lock.json"
---

# Android

## Release: R8 y ofuscación

Google Play exige al menos 25% del DEX ofuscado (fecha límite: febrero de 2027). `Platforms/Android/R8Ofuscacion.targets` quita el `-dontobfuscate` que agrega el SDK de .NET y conserva las clases del runtime y los campos usados desde C#.

Tras actualizar .NET, MAUI o el workload, compila en Release y verifica:
- El log de R8 usa `proguard_xamarin_ofuscable.cfg`, no `proguard_xamarin.cfg`.
- `bin/Release/net10.0-android/mapping.txt` tiene clases renombradas.

Si Release falla con `ClassNotFoundException`, `NoSuchMethodError` o `NoSuchFieldError`, falta un `-keep`: agrégalo en un `.cfg` como `ProguardConfiguration`. No quites la ofuscación.

## Arquitecturas

Release fija `android-arm;android-arm64;android-x64`. Desde .NET 10 el valor por defecto no incluye `android-arm`, y Play marca como no compatibles los celulares de 32 bits.

Si cambias esa lista o actualizas .NET, regenera el lock file y después restaura completo:

```bash
dotnet restore ContaBeeMovil/ContaBeeMovil.csproj -p:Configuration=Release -p:ContaBeeAndroidOnly=true --force-evaluate
dotnet restore
```

Confirma que el AAB contenga `base/lib/armeabi-v7a`.

## Red en Android viejos

- Los clientes del API usan el handler nativo (`ConHandlerNativo()` en `MauiProgram.cs`). El de .NET ignora `network_security_config.xml`.
- El certificado `sectigo_public_server_auth_root_r46.pem` es un parche temporal; ver cuándo quitarlo en `CONTEXT.md`.

## Otros

- Mínimo Android 7 (API 24), exigido por la protección automática de Play.
- Orientación vertical fija. Android 16 la ignora en pantallas grandes.
- Los avisos de Play sobre `setStatusBarColor` y `setNavigationBarColor` vienen de la librería Material de Google, no de nuestro código.
- Widgets (`WidgetCaptura`, `WidgetCapturaCompacto`): filtra `LaunchedFromHistory` solo en `OnCreate`. En `OnNewIntent`, algunos launchers lo marcan en toques legítimos.
- Los nombres de imágenes van en minúsculas; con mayúsculas no compila.
- Pon la sombra en un `Border`, no en una `Image` con transparencia: Android dibuja la sombra del rectángulo.
