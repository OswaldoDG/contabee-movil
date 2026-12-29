# Emparejar el diseño de la app (etapa A)

**Estado:** aprobado el 2026-12-28; las 6 etapas, integradas en `release2.5` el 2026-12-29.

## Objetivo

Que todas las pantallas usen los mismos tamaños, esquinas, colores y componentes, sin cambiar el estilo de la app: se conservan el amarillo, las tarjetas y la mascota.

La etapa B (renovar la imagen) irá después, en otra rama. Por eso aquí los valores quedan en un solo lugar: B debe poder cambiar `Resources/Styles/` sin rehacer pantallas.

## Situación actual

Medido el 2026-12-28 en 69 archivos XAML:

- 54 botones con 24 combinaciones de estilo, alto, esquina y letra.
- 235 `Border` con 83 combinaciones; 402 textos con 53.
- 18 tamaños de letra y otros 17 de íconos.
- 39 campos de texto: 3 usan `SfTextInputLayout` (login y recuperar contraseña) y los demás se arman a mano de 6 formas.
- 702 valores escritos directo en las pantallas (`FontSize`, `StrokeShape`, `CornerRadius` y colores). `PaginaCaptura` tiene 82.
- Dos tipografías mezcladas: los campos usan Open Sans y los textos, la del sistema. `Styles.xaml` y `AppStyles.xaml` definen el estilo base de `Label` y de `Border`, y gana el segundo.
- **Error visible:** en modo oscuro, el color `Icon` es casi negro. Hay íconos que apenas se ven en Mi cuenta, registro, cambiar y restablecer contraseña, eliminar cuenta, vincular y login.
- Los textos secundarios sobre tarjeta oscura, los errores y los enlaces amarillos en claro no llegan al contraste mínimo recomendado de 4.5.

## Fuera de esta etapa

- Cambiar la imagen, el orden de los elementos o los textos.
- Cambiar flujos, lógica o backend.
- Dividir `PaginaCaptura` y unificar Devoluciones con Comprobaciones: son cambios aparte.

## Opciones consideradas

| Opción | A favor | En contra |
|---|---|---|
| **1. Estilos de XAML y pocas vistas compartidas** (elegida) | Aprovecha lo que ya hay; MAUI lo resuelve solo; B cambia un archivo | Hay que tocar todas las pantallas una vez |
| 2. Un control propio para cada elemento | Pantallas más cortas | Mucho código nuevo que mantener y más capas al dibujar |
| 3. Otra librería de controles | Componentes ya hechos | Dependencia nueva, otro estilo y riesgo al actualizar MAUI |

## Reglas

### Letra: 7 tamaños, tipografía del sistema

| Estilo | Tamaño | Uso | Sustituye a |
|---|---|---|---|
| `Caption2` (nuevo) | 11 | Contadores y notas mínimas | 9, 10, 11 |
| `Caption1` | 13 | Texto secundario, etiquetas, errores | 12, 12.5, 13 |
| `Body2` | 15 | Texto dentro de tarjetas y listas | 14, 15 |
| `Body1` | 17 | Texto principal, botones y campos | 16, 17 |
| `Title3` | 20 | Título de sección y de ventana | 18, 20 |
| `Title2` | 24 (hoy 22) | Título de página | 22, 24, 25, 26 |
| `Title1` | 28 | Cifras y títulos grandes | 28, 36, 44 |

Cada uno tiene su versión `Strong` para negritas. Son los estilos que ya existen; se quita Open Sans.

### Íconos: 5 tamaños

16, 20, 24, 32 y 48, los mismos en que FluentUI dibuja sus íconos.

### Esquinas, alturas y espacios

| | Valores |
|---|---|
| Esquinas | 8 etiquetas · 12 botones y campos · 16 tarjetas y ventanas |
| Alturas | 48 campos, listas desplegables y botones · 44 botones de ícono |
| Espacios | 4 · 8 · 12 · 16 · 24. Margen de página 16, relleno de tarjeta 12, relleno de ventana 16 |

Lo circular (fotos, puntos de estado) queda circular.

### Colores

La paleta se conserva. Solo cambian los que hoy se leen mal o están repetidos:

| Clave | Cambio | Motivo |
|---|---|---|
| `Icon` | Oscuro: `#232323` → `#f2f1f0`; absorbe a `SecondaryIcon` | Hoy no se ve. Sobre amarillo se usa `OnPrimary` |
| `CardBackground` | Fondo de toda tarjeta y ventana; absorbe a `SecondaryBackground` | El gris `#505050` del modo oscuro baja el contraste |
| `Accent1` | Oscuro: `#7a7a7a` → `#4a4a4a` | Borde más discreto sobre la tarjeta nueva |
| `Error` | Claro: `#d65c5c` → `#c23f3f` | Contraste de 3.8 a 5.1 |
| `ErrorRelleno` (nuevo) | `#c23f3f` en ambos | Etiqueta roja con texto blanco: hoy 3.0 en oscuro |
| `Success` | Claro: `#3c8c7b` → `#2e7566` | Contraste de 4.0 a 5.4 |
| `Colab` | `#0E9E86` → `#0B7D6A` | Texto blanco encima: de 3.4 a 5.0 |

- El amarillo y `Warning` no se usan como texto en modo claro. Los enlaces usan `StatLabel`: negro en claro y amarillo en oscuro.
- Ninguna pantalla escribe colores en hexadecimal. Excepción: los fondos oscuros fijos de cámara y visores.

## Componentes

| Componente | Cómo queda |
|---|---|
| Botón | `PrimaryButton`, `SecondaryButton` y `DangerButton` (nuevo). Se quita `CleanLogsButton` |
| Botón con carga | `BotonCargando`, que ya existe |
| Campo de texto | `SfTextInputLayout`, como en el login: el nombre no desaparece al escribir, muestra el error y trae el ojo de la contraseña |
| Lista desplegable | `SelectorFlotante`, que ya existe |
| Tarjeta | `ElevatedCard`, que ya existe, con las reglas nuevas |
| Etiqueta | Estilo `Etiqueta` (nuevo) y una variante por color |
| Ventana | Estilo `TarjetaPopup` (nuevo) para los 14 popups: título, contenido y botones abajo |
| Encabezado | La barra nativa en todas las páginas; tres dibujan hoy su propia flecha |
| Carga | `EsqueletoListaView` en listas y `CargandoOverlay` en acciones |
| Lista vacía | `ListaVaciaView` (nueva): ícono de la sección en un círculo, título, y detalle y botón opcionales |

Los selectores nativos de fecha, los interruptores y las casillas solo toman los colores comunes.

## Etapas

Beto prueba cada una en el celular, en claro y en oscuro, antes de seguir con la siguiente.

1. **Base:** reglas, componentes y una página de muestra en modo desarrollador con todos juntos. Cambiar los estilos ya mueve un poco las pantallas que los usan.
2. **Acceso:** login, registro, confirmar cuenta, recuperar y restablecer contraseña, cargando y sin conexión.
3. **Menú y perfil:** menú lateral, Mi cuenta, contraseña, eliminar cuenta, RFC, tarjetas, resumen de licencia, invitar, sugerencias y acerca de.
4. **Inicio y listas:** Inicio, Facturación, Devoluciones, Comprobaciones, sus detalles, filtros y ventanas.
5. **Tienda, Cupones y Equipo.**
6. **Captura**, cámara y visores. Va al final por ser la más grande y delicada.

Al terminar, se integra en `release2.5` y se borran los estilos y colores que quedaron sin uso. Mientras tanto, los arreglos de producción se hacen en `release2.5` y se traen a esta rama.

## Cómo se comprueba

- **Prueba automática** en `ContaBeeMovil.Tests`: falla si una pantalla ya emparejada vuelve a tener `FontSize`, `StrokeShape`, `CornerRadius` o colores escritos a mano. Las pendientes van en una lista que se vacía etapa por etapa.
- **En cada etapa:** compilar Android e iOS, y revisar en el celular claro y oscuro, pantalla chica, letra grande del sistema y teclado abierto.

## Riesgos

- **Textos que ya no caben:** 12 pasa a 13 y 16 a 17. Se revisa sobre todo en tarjetas y en filas con dos botones.
- **Campos nuevos en 36 lugares:** cambia el control, no la lógica. En cada formulario se prueba validación, ojo de contraseña y orden del teclado.
- **Colores puestos desde C#:** unos 40 valores en 16 archivos; se cambian en la etapa de su pantalla.
