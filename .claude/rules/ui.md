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
- Letra: `Caption2` 11, `Caption1` 13, `Body2` 15, `Body1` 17, `Title3` 20, `Title2` 24 y `Title1` 28. Negritas con `Strong` de `Caption2` a `Body1`.
- Botones: `PrimaryButton`, `SecondaryButton`, `DangerButton` y `BotonCargando`. Tarjetas: `ElevatedCard`. Ventanas: `TarjetaPopup`. Etiquetas: `Etiqueta*`; en una tarjeta de lista, los datos van en `EtiquetaBorde` y la columna derecha en `ColumnaTarjeta`. Botón redondo: `CircleIconButton`, y `CircleIconButtonPrimary` para la acción principal. Barra fija de abajo: `BarraInferior`. Fila de menú: `FilaOpcion` (la flecha sale sola si tiene `Tapped`; un interruptor o estado va en `Extra`). Saldo de créditos: `SaldoCreditoView`. Persona del equipo: `EquipoCardView`. Instrucciones numeradas: `PasoView`. Letras del código de vinculación: `CajaCodigo`. Lista vacía: `ListaVaciaView` (`Icono` es el del menú de esa sección, o la lupa en una búsqueda; `Texto` es el título, de dos o tres palabras; la explicación va en `Detalle`). Opción que se enciende al tocarla: `ChipOpcion` con `ChipTexto`. Botón flotante: `FabBorder` con `FabIcon`, y su versión `Neutro` para acciones secundarias. Ojo de contraseña: `OjoContrasena` en el `TrailingView`, no `EnablePasswordVisibilityToggle` (ese toma el color del borde). Requisitos de contraseña: `RequisitosContrasenaView`; la regla está en `Helpers/RequisitosContrasena.cs`. Casillas: `Casilla`, no `CheckBox` (su palomita es un hueco que deja ver el fondo y se pierde en claro). Interruptores: `Switch` sin colores propios, salvo la bolita del de modo claro/oscuro, siempre amarilla.
- Abrir una pantalla tarda de 1.6 a 2.7 s: el toque que la abre va en `IconoCargando.EjecutarAsync(sender, ...)`, que cambia el ícono por un indicador e ignora el segundo toque. Usa `Tapped`, no `Command`: necesita el control tocado. Para un botón con texto que espera al servidor, `BotonCargando`.
- `CollectionView` en iOS: muéstralo antes de agregarle el primer elemento, y dale alto fijo a la celda si lo tiene. En Tarjetas, la primera salía cortada.
- Espacios: 4, 8, 12, 16 y 24. Margen de página 16; en las listas con filtros, 8 (filtros, tarjetas y botón flotante): con 16 los datos de la tarjeta se parten en dos renglones.
- Campos: `SfTextInputLayout` con un `Entry` dentro y sin medidas propias. Miden 48 de alto (`AltoCampo`), igual que `SelectorFlotante` y los botones: con 56 se veían enormes en celulares de baja resolución; en los filtros de las listas y en la captura, 44. En los filtros, el texto va en un `Border` con `Selector` y un `Entry` con `EntradaFiltro`, para verse igual que las listas desplegables. `ErrorText` solo se dibuja con `ReserveSpaceForAssistiveLabels`; el estilo común lo activa cuando `HasError` es verdadero.
- Campo de varias líneas (`Editor`): estilo `CampoLargo`; sin él, el texto queda pegado al nombre del campo.
- Para reaccionar al teclado usa `VigilanteTeclado`, no el foco: en Android, al cerrarlo con "atrás", el campo sigue enfocado.
- Contador de caracteres: estilo `ContadorCampo` en el `TrailingView`, con los estados `Empty`, `Valid` e `Invalid`. El `TrailingView` necesita `WidthRequest`: sin él, el campo le reserva 24.
- Control de dos o más opciones: estilo `Segmento` en el contenedor (`Alternate`) y en cada opción (`Primary` la elegida).
- El amarillo y `Warning` no van como texto en modo claro; los enlaces usan `LinkLabel`. Excepción pedida por Beto: "Recupérala" en el login.
- Al cambiar un estilo, revísalo en la página de muestra: Acerca de → Muestra de diseño, con el modo desarrollador activo.

## Colores y estilos

- Usa los de `Resources/Styles/` con `{toolkit:AppThemeResource ...}`. No escribas colores fijos: todo debe verse bien en tema claro y oscuro.
- En oscuro, cada capa es apenas más clara que la de abajo: `Background` y `FondoLista`, luego `AppBarPrimary`, `CardBackground`, `Alternate` y los bordes (`Accent1`). El fondo de una lista es `FondoLista`, no `Accent1`: con el fondo más claro que las tarjetas se veían franjas.
- `AppBarPrimary` también está escrito en `AppShell.xaml.cs` y en `values-night/colors.xml`. Cámbialos juntos.
- Desde C#, usa `UIHelpers.AsignarColor(...)` en controles que se quedan en pantalla: cambia con el tema. `UIHelpers.GetColor(...)` da el color del momento y se queda fijo.
- `SwipeView` lleva color de fondo en él y en su contenido; sin los dos, al cambiar de tema queda una banda del color anterior.
- El ícono de un botón que se puede desactivar toma su color del `TextColor` del botón, no de `OnPrimary`: apagado en oscuro, no se veía.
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
- El contenido va en un `Border` con `TarjetaPopup`; `UIHelpers.AjustarAnchoPopup` le da el ancho común. Si lleva campos y puede no caber con el teclado abierto, mete el contenido en un `ScrollView` con el estilo `ScrollPopup` (sin él, en Android queda un hueco al final) y llama también a `UIHelpers.LimitarAltoPopup`.
- `AlertaPopup` es genérico; no le agregues diseño de una pantalla concreta.

## Pestañas

`MainTabbedPage` cambia su `Content` a mano; no es un `TabbedPage` nativo, y es intencional.

- Las columnas de `SimpleTabBar` no miden lo mismo: "Comprobaciones" no cabe en una quinta parte del ancho. Si cambias un nombre, revisa `Anchos` en su código y `ColumnDefinitions` en el XAML.
- `OnRaizAcomodada` repone el espacio de los botones de Android, que MAUI 10 pierde al cambiar de tema. Quítalo al pasar a MAUI 11.
- **`OnAppearing` no corre en las páginas de las pestañas.** Usa `OnTabActivated()`.
- La visibilidad la decide `TabVisible(i)`: el modo simple ("Vista básica") oculta Devoluciones y Comprobaciones, y Equipo tiene sus propias reglas.
- En páginas que se crean cada vez que se abren, suscríbete a `AppState.PropertyChanged` en `OnAppearing` y quítalo en `OnDisappearing`; en el constructor, la página nunca se libera.

## Textos

- "Colaborador" es la persona del equipo; no lo confundas con el crédito de Colaboración. Desactivarlo solo afecta a esa cuenta fiscal, no a su cuenta de ContaBee.
- Textos cortos, en español de México y de "tú". Fechas `dd/MM/yyyy` y montos con centavos.
- Los estados de un reembolso se muestran con `EstadoReembolso.Texto`; al servidor se manda el nombre del enum.
