---
paths:
  - "ContaBeeMovil/**/*.xaml"
  - "ContaBeeMovil/**/*.xaml.cs"
---

# Interfaz

## Íconos

Usa **FluentUI**; recurre a otra fuente solo si el glifo no existe. Material Symbols se usa solo en las pestañas de Facturación, Devoluciones y Comprobaciones.

```xml
<!-- xmlns:f="clr-namespace:Fonts" -->
<Label Text="{x:Static f:FluentUI.arrow_clockwise_20_regular}" FontFamily="FluentUI" FontSize="20" />
```

Los rellenos están en `FluentUIFilled`, con `FontFamily="FluentUIFilled"`.

## Colores y estilos

- Usa los de `Resources/Styles/` con `{toolkit:AppThemeResource ...}`. No escribas colores fijos: todo debe verse bien en tema claro y oscuro.
- Desde C#, usa `UIHelpers.AsignarColor(...)` en controles que se quedan en pantalla: cambia con el tema. `UIHelpers.GetColor(...)` da el color del momento y se queda fijo.
- No quites `ConfigChanges.UiMode` de `MainActivity`: sin él, Android reconstruye toda la pantalla al cambiar de tema. `AplicarTemaALaVentana()` actualiza las barras y el fondo de la ventana con el tema de la app, no con el que avisa Android: ese es el del celular.
- Antes de borrar un estilo, busca también su nombre en C#: `UIHelpers.GetColor("...")`, `ResolveColor("...")` y `SetDynamicResource`.

## Splash y animación de entrada

- `Helpers/AnimacionEntrada.cs` pone una capa idéntica al splash y luego lleva el logo al login o lo desvanece. El logo mide 180 en 4 lugares que deben coincidir: esa clase, los dos `maui_splash.xml` de Android y `LaunchScreen.storyboard` de iOS. En Android el logo es `contabee`, no `splash`: MAUI rellena de blanco el fondo de ese último.
- Toda pantalla que pueda ser la primera al abrir la app llama a `AnimacionEntrada.TerminarAsync()` en `OnAppearing`.
- El splash sigue el tema elegido en la app solo desde Android 12 (`GuardarTemaParaElSplash` en `MainActivity`). En iOS y Android anterior sigue el del celular: el sistema lo pinta antes de que corra la app y no hay forma de cambiarlo.
- `Platforms/Android/Resources/values/styles.xml` no se compila (el `.csproj` lo excluye): el tema del splash es el de MAUI.

## XAML

- **No agregues `Inflator` a ningún `MauiXaml`.** Causa `No embeddedresource found for __XamlGeneratedCode__` al arrancar. El motivo está en `ContaBeeMovil.csproj`.
- Si ese error aparece, compila con `-p:EmitCompilerGeneratedFiles=true` y busca el hash: el archivo que lo declara es el culpable.

## Popups

- Viven en `Views/` y usan CommunityToolkit.Maui. `ShowPopupAsync` está en `CommunityToolkit.Maui.Extensions`.
- `AlertaPopup` es genérico; no le agregues diseño de una pantalla concreta.

## Pestañas

`MainTabbedPage` cambia su `Content` a mano; no es un `TabbedPage` nativo, y es intencional.

- **`OnAppearing` no corre en las páginas de las pestañas.** Usa `OnTabActivated()`.
- La visibilidad la decide `TabVisible(i)`: el modo simple ("Vista básica") oculta Devoluciones y Comprobaciones, y Equipo tiene sus propias reglas.
- En páginas que se crean cada vez que se abren, suscríbete a `AppState.PropertyChanged` en `OnAppearing` y quítalo en `OnDisappearing`; en el constructor, la página nunca se libera.

## Textos

- "Colaborador" es la persona del equipo; no lo confundas con el crédito de Colaboración. Desactivarlo solo afecta a esa cuenta fiscal, no a su cuenta de ContaBee.
- Textos cortos, en español de México.
