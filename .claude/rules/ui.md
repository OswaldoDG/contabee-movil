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
<Label Text="{x:Static f:FluentUI.arrow_clockwise_20_regular}" Style="{StaticResource Icono20}" />
```

Los rellenos están en `FluentUIFilled`, con `FontFamily="FluentUIFilled"` además del estilo. Tamaños: `Icono16`, `20`, `24`, `32` y `48`. Sobre amarillo, `TextColor` es `OnPrimary`.

## Medidas y componentes

- Una pantalla no escribe `FontSize`, `CornerRadius`, `StrokeShape` ni colores: usa los estilos de `AppStyles.xaml`. `DisenoEmparejadoTests` lo revisa.
- Si un botón con ícono se puede apagar, el color del ícono se enlaza a `TextColor` del botón: con `OnPrimary` fijo se pierde (modelo: "Enviar" en `PaginaCaptura`).
- Letra: `Caption2` 11, `Caption1` 13, `Body2` 15, `Body1` 17, `Title3` 20, `Title2` 24 y `Title1` 28; `Cifra` (38) es solo para el total de Inicio. Negritas con `Strong` de `Caption2` a `Body1`.
- Botones: `PrimaryButton`, `SecondaryButton`, `DangerButton` y `BotonCargando`. Tarjetas: `ElevatedCard`. Ventanas: `TarjetaPopup`. Etiquetas: `Etiqueta*`, solo para un estado o tipo; el estado de una factura, devolución o comprobación va en `EtiquetaEstado`, que elige el color. Tarjeta de lista: `TarjetaLista`, con el dato principal en `Title3`, el estado a la derecha, lo demás en texto sin cajas y las acciones en `BotonIcono` (modelo: `LoteCapturaCardView`). Filtros de una lista: `SelectorFlotante` con `ChipFiltro`, y `BotonFiltro` para ordenar; elegir busca al momento, y lo que no cabe va en `FiltrosPopup` (modelo: `FiltrosFacturasView`). El mes y la persona ya tienen el suyo: `SelectorMeses` y `SelectorPersonas`; lo elegido se guarda con `FiltrosGuardados`. Botón redondo: `CircleIconButton`. Barra fija de abajo: `BarraInferior`. Fila de menú: `FilaOpcion`, junto con las de su sección en un `Border` con `GrupoFilas` y un `VerticalStackLayout` con `FilasDeGrupo` (`Secundaria` para las poco usadas, sin tarjeta; la flecha sale sola si tiene `Tapped`; un interruptor o estado va en `Extra`). Saldo de créditos: `SaldoCreditoView`, tres en fila separados con `SeparadorDatos`. Persona del equipo: `EquipoCardView`. Instrucciones numeradas: `PasoView`. Letras del código de vinculación: `CajaCodigo`. Lista vacía: `ListaVaciaView` (`Icono` es el del menú de esa sección, o la lupa en una búsqueda; `Texto` es el título, de dos o tres palabras; la explicación va en `Detalle`). Opción que se enciende al tocarla: `ChipOpcion` con `ChipTexto`. Botón flotante: `FabBorder` con `FabIcon`, y su versión `Neutro` para acciones secundarias. Ojo de contraseña: `OjoContrasena` en el `TrailingView`, no `EnablePasswordVisibilityToggle` (ese toma el color del borde). Requisitos de contraseña: `RequisitosContrasenaView`; la regla está en `Helpers/RequisitosContrasena.cs`. Casillas: `Casilla`, no `CheckBox` (su palomita es un hueco que deja ver el fondo y se pierde en claro). Interruptores: `Switch` sin colores propios, salvo la bolita del de modo claro/oscuro, siempre amarilla.
- Espacios: 4, 8, 12, 16 y 24. Margen de página 16; en las listas con filtros, 12 (filtros, tarjetas y botón flotante).
- Campos: `SfTextInputLayout` con un `Entry` dentro y sin medidas ni colores propios. No llevan relleno: el control lo recorta detrás del nombre y se ve un rectángulo del color de la página. Uno de varias líneas (`Editor`) lleva el estilo `CampoLargo`. Una lista desplegable junto a ellos lleva el estilo `SelectorCampo`. Miden 48 de alto (`AltoCampo`), igual que `SelectorFlotante` y los botones: con 56 se veían enormes en celulares de baja resolución; en los filtros de las listas y en la captura, 44. En la ventana de filtros, el texto va en un `Border` con `Selector` y un `Entry` con `EntradaFiltro`, para verse igual que las listas desplegables. `ErrorText` solo se dibuja con `ReserveSpaceForAssistiveLabels`; el estilo común lo activa cuando `HasError` es verdadero.
- Para reaccionar al teclado usa `VigilanteTeclado`, no el foco: en Android, al cerrarlo con "atrás", el campo sigue enfocado.
- Contador de caracteres: estilo `ContadorCampo` en el `TrailingView`, con los estados `Empty`, `Valid` e `Invalid`. El `TrailingView` necesita `WidthRequest`: sin él, el campo le reserva 24.
- Control de dos o más opciones: estilo `Segmento` en el contenedor (`Alternate`) y en cada opción (`Primary` la elegida).
- El amarillo y `Warning` no van como texto en modo claro; los enlaces usan `LinkLabel`. Excepción pedida por Beto: "Recupérala" en el login.
- Al cambiar un estilo, revísalo en la página de muestra: Acerca de → Muestra de diseño, con el modo desarrollador activo.

## Colores y estilos

- El amarillo señala lo que se toca o lo que está activo; no se usa de adorno. Las tarjetas no llevan borde ni sombra: se separan del fondo por el color, y adentro no van más cajas.
- `Background` también está escrito en `colors.xml` (`values` y `values-night`), en `MauiSplashScreen` del `.csproj` y en el `StatusBarBehavior` de `PaginaLogin` y `PaginaCargando`. Cámbialos juntos o se nota un salto al abrir la app.
- `Auto` y `Colab` son fondos con texto blanco. Para un punto o una línea sobre la tarjeta usa `AutoMarca` y `ColabMarca`: los otros casi no se ven en oscuro.
- Usa los de `Resources/Styles/` con `{toolkit:AppThemeResource ...}`. No escribas colores fijos: todo debe verse bien en tema claro y oscuro.
- Desde C#, usa `UIHelpers.AsignarColor(...)` en controles que se quedan en pantalla: cambia con el tema. `UIHelpers.GetColor(...)` da el color del momento y se queda fijo.
- Un `SwipeView` lleva el color de fondo en él y también en su contenido: si el contenido no trae uno, MAUI le copia el del momento y ya no cambia con el tema.
- No quites `ConfigChanges.UiMode` de `MainActivity`: sin él, Android reconstruye toda la pantalla al cambiar de tema. `AplicarTemaALaVentana()` actualiza las barras y el fondo de la ventana con el tema de la app, no con el que avisa Android: ese es el del celular.
- Antes de borrar un estilo, busca también su nombre en C#: `UIHelpers.GetColor("...")`, `ResolveColor("...")` y `SetDynamicResource`.

## Splash y animación de entrada

- `Helpers/AnimacionEntrada.cs` pone una capa idéntica al splash y luego lleva el logo al login o lo desvanece. El logo mide 180 en 4 lugares que deben coincidir: esa clase, los dos `maui_splash.xml` de Android y `LaunchScreen.storyboard` de iOS. En Android el logo es `contabee`, no `splash`: MAUI rellena de blanco el fondo de ese último.
- Toda pantalla que pueda ser la primera al abrir la app llama a `AnimacionEntrada.TerminarAsync()` en `OnAppearing`.
- El splash sigue el tema elegido en la app solo desde Android 12 (`GuardarTemaParaElSplash` en `MainActivity`). Se guarda al salir de la app: si Visual Studio la cierra al instalar, el siguiente splash puede salir con el tema anterior; no es un error. En iOS y Android anterior sigue el del celular: el sistema lo pinta antes de que corra la app y no hay forma de cambiarlo.
- `Platforms/Android/Resources/values/styles.xml` no se compila (el `.csproj` lo excluye): el tema del splash es el de MAUI.

## XAML

- **No agregues `Inflator` a ningún `MauiXaml`.** Causa `No embeddedresource found for __XamlGeneratedCode__` al arrancar. El motivo está en `ContaBeeMovil.csproj`.
- Si ese error aparece, compila con `-p:EmitCompilerGeneratedFiles=true` y busca el hash: el archivo que lo declara es el culpable.

## Popups

- Viven en `Views/` y usan CommunityToolkit.Maui. `ShowPopupAsync` está en `CommunityToolkit.Maui.Extensions`.
- El contenido va en un `Border` con `TarjetaPopup`; `UIHelpers.AjustarAnchoPopup` le da el ancho común. Si lleva campos y puede no caber con el teclado abierto, mete el contenido en un `ScrollView` con el estilo `ScrollPopup` (sin él, en Android queda un hueco al final) y llama también a `UIHelpers.LimitarAltoPopup`.
- El título va en `Title3`, sin línea debajo y centrado; a la izquierda solo si lleva X para cerrar. El nombre de un dato va en `Caption1` con `SecondaryText`, y su valor en `Body2Strong`.
- `AlertaPopup` es genérico; no le agregues diseño de una pantalla concreta.

## Pestañas

`MainTabbedPage` cambia su `Content` a mano; no es un `TabbedPage` nativo, y es intencional.

- Las columnas de `SimpleTabBar` no miden lo mismo: "Comprobaciones" no cabe en una quinta parte del ancho. Si cambias un nombre, revisa `Anchos` en su código y `ColumnDefinitions` en el XAML.
- **`OnAppearing` no corre en las páginas de las pestañas.** Usa `OnTabActivated()`.
- `OnRaizAcomodada` (Android) repone el espacio de los botones del sistema si MAUI 10 lo pierde al cambiar de tema. MAUI 11 ya lo corrige: quítalo al actualizar.
- La visibilidad la decide `TabVisible(i)`: el modo simple ("Vista básica") oculta Devoluciones y Comprobaciones, y Equipo tiene sus propias reglas.
- En páginas que se crean cada vez que se abren, suscríbete a `AppState.PropertyChanged` en `OnAppearing` y quítalo en `OnDisappearing`; en el constructor, la página nunca se libera.

## Textos

- "Colaborador" es la persona del equipo; no lo confundas con el crédito de Colaboración. Desactivarlo solo afecta a esa cuenta fiscal, no a su cuenta de ContaBee.
- Textos cortos, en español de México.
