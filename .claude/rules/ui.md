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
