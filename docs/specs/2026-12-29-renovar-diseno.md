# Renovar la imagen de la app (etapa B)

**Estado:** aprobado el 2026-12-29. Las 5 etapas están programadas y vistas en Android; falta iOS.

## Objetivo

Que la app se vea más limpia y profesional: menos bordes, menos cajas y menos amarillo, con el dato importante primero. Se conservan la marca (amarillo, panal y mascota), todas las funciones y todos los datos.

Continúa la [etapa A](2026-12-28-emparejar-diseno.md), que dejó los valores en `Resources/Styles/`.

## Situación actual

- Cada tarjeta tiene borde y sombra, y muchas llevan otras cajas con borde adentro.
- El amarillo se usa para todo: franjas, la barra de la cuenta fiscal, avisos y botones. No indica qué se puede tocar.
- En las listas, el panel de filtros empieza abierto, ocupa varias filas y empuja los resultados.
- En la tarjeta de factura, el monto y el estado compiten con el número, las iniciales y las etiquetas.
- En modo oscuro, los colores de Autoservicio y Colaboración apenas se distinguen sobre la tarjeta: contraste de 2.6 y 3.3, cuando el mínimo recomendado es 3 para un gráfico y 4.5 para un texto.

## Fuera de esta etapa

- Cambiar flujos, lógica o backend, salvo los dos cambios de uso que se describen en Filtros y en Tarjetas de lista.
- Dividir `PaginaCaptura` y unificar Devoluciones con Comprobaciones: siguen siendo cambios aparte.
- Una tipografía propia: se queda la del sistema.
- El ícono de la app y el widget de Android.

## Opciones consideradas

Se compararon con bocetos de Inicio, Facturación y Mi cuenta, en claro y en oscuro.

| Opción | Idea | Resultado |
|---|---|---|
| **1. Limpia** | Tarjetas blancas sin borde sobre fondo gris claro; amarillo solo en lo activo | **Elegida.** La más clara de leer y la que menos cambia la forma de usar la app |
| 2. Panal | Hexágonos y amarillo como protagonistas | Más personalidad, pero carga las pantallas con muchos datos |
| 3. Recibo | Facturas con forma de ticket | Distinta, pero cada tarjeta ocupa más y solo sirve en las listas |
| 4. Estilo Apple | Título grande, listas agrupadas y barra translúcida | Se ve ajena en Android, y la transparencia es cara de lograr en MAUI |
| 5. Mezcla de 1 y 4 | Limpia con títulos grandes y filas agrupadas | Descartada: el título grande quita espacio en pantallas chicas |

## Reglas

### Colores

| Clave | Claro | Oscuro | Uso |
|---|---|---|---|
| `Background` | `#fefdfc` → `#eeeeec` | `#141414` → `#121212` | Fondo de toda pantalla, encabezado y barra de pestañas |
| `CardBackground` | `#ffffff` | `#1E1E1E` → `#212121` | Tarjetas, ventanas y listas desplegables. Los campos de texto no llevan relleno |
| `Alternate` | `#f2f1f0` → `#e0e0dd` | `#3a3a3a` → `#333333` | Botones de ícono, controles de opciones y estados neutros |
| `GraficaSolicitados` | `#E65100` | `#E65100` → `#ff8a4c` | Línea y leyenda de la gráfica |
| `AutoMarca` (nueva) | `#2456C9` | `#6f97f5` | Punto que identifica al crédito de Autoservicio |
| `ColabMarca` (nueva) | `#0B7D6A` | `#35b8a0` | Punto que identifica al crédito de Colaboración |
| `EstadoOk` / `EstadoOkTexto` (nuevas) | `#e0f0ec` / `#22594e` | `#1d3a34` / `#8fdccb` | Estado terminado |
| `EstadoError` / `EstadoErrorTexto` (nuevas) | `#fbe5e5` / `#a32f2f` | `#482323` / `#ffb0b0` | Estado con error |

- En claro, `Background` empezó en `#f6f6f5`, pero las tarjetas se perdían. Con `#eeeeec` se separan igual que en oscuro; `Alternate`, `SecondaryText`, `Accent1`, `Disabled` y `Error` se oscurecieron en la misma proporción.
- Los demás colores no cambian. `Auto` y `Colab` siguen igual porque llevan texto blanco encima; por eso las marcas son claves aparte.
- Contraste calculado de los textos sobre el fondo, la tarjeta y los estados: mínimo 4.6. Sobre `Alternate` el texto va en `PrimaryText`; el gris secundario ahí se queda en 4.2.
- **El amarillo señala lo que se toca o lo que está activo:** botón principal, botón flotante, pestaña actual, opción elegida e interruptor encendido. También identifica al crédito de Captura. Se quita de las franjas y los adornos.
- `AppBarPrimary` desaparece: el encabezado usa `Background`.

### Forma y espacio

| | Valores |
|---|---|
| Tarjeta | Sin borde ni sombra, esquina 18, relleno 16 |
| Ventana | Esquina 20; conserva la sombra porque flota sobre la pantalla |
| Botones y campos | Sin cambio: 48 de alto y esquina 12. Los campos conservan su borde, que es lo que los distingue sobre una tarjeta blanca |
| Chip de filtro | 36 de alto y área de toque de 44 |
| Etiqueta de estado | Redondeada por completo, fondo suave y texto del mismo tono |
| Márgenes | 16 en las páginas y 12 en las listas. Entre tarjetas, 12 |

Dentro de una tarjeta no van más cajas: los datos se separan con espacio, con el peso de la letra o con una línea delgada.

### Letra

Los 7 tamaños de la etapa A y uno nuevo, `Cifra` (38, negritas), solo para el total de Inicio.

## Componentes

### Encabezado

Una línea compacta con el color del fondo. El título va a la izquierda, junto al menú o a la flecha de regreso, con el mismo tamaño en todas las páginas. Sigue siendo la barra nativa. iOS centra el título por su cuenta: si alinearlo obliga a rehacer el encabezado de cada página, ahí se queda centrado.

### Barra de pestañas

El ícono de la pestaña actual va dentro de una cápsula amarilla de 52×28 y su nombre en negritas. Las demás, en gris. Se quita la línea inferior. Las columnas conservan sus anchos, porque "Comprobaciones" no cabe en uno igual al resto.

### Cuenta fiscal

Deja de ser una franja amarilla. Es una barra del color de tarjeta, de 44 de alto y con margen, arriba de las pestañas: persona y RFC a la izquierda, ubicación y código postal a la derecha. Cada lado abre la misma ventana que hoy. Si muestra el nombre fiscal, se corta con puntos suspensivos.

### Filtros (cambio de uso)

El panel se vuelve una fila de chips:

| Lista | Chips | En la ventana de filtros |
|---|---|---|
| Facturación | Mes, Estado, Creador | Envío, Tipo, RFC |
| Devoluciones | Mes, Estado, Destinatario | No lleva |
| Comprobaciones | Mes, Estado, Destinatario | Cumplimiento |
| Equipo | Estado, Puede capturar | Nombre o correo |

- **Mes y año se eligen juntos** ("Dic 2026"), del mes actual hacia atrás hasta enero del año anterior: los mismos dos años de hoy, sin los meses que aún no llegan.
- **Elegir una opción busca de inmediato.** Hoy hay que tocar además el botón de buscar.
- Un chip con filtro puesto muestra su valor y se ve oscuro; sin filtro, muestra su nombre.
- A la derecha quedan fijos dos botones: ordenar, y filtros en las listas que lo llevan. El de filtros se marca si adentro hay algo puesto.
- La ventana de filtros tiene "Buscar" y "Limpiar". "Limpiar" quita todos los filtros, también los de los chips, y vuelve al mes actual.
- Si los chips no caben, la fila se desliza hacia un lado.
- Los filtros guardados en el teléfono conservan su formato: al actualizar, nadie pierde los suyos.

El chip reutiliza `SelectorFlotante` con otro aspecto.

### Tarjetas de lista (cambio de uso)

Primero el monto y el estado; después, el resto en texto normal, sin cajas. No se quita ningún dato.

| Tarjeta | Primera línea | Después |
|---|---|---|
| Factura | Monto · estado | RFC del emisor; uso de CFDI; fecha y forma de pago; número e iniciales de quien la creó, con los botones de foto, PDF y XML |
| Factura en proceso | Uso de CFDI · "Pendiente" o "En proceso" | Los datos que ya se tienen |
| Factura con error | Motivo · "No se pudo" | Los datos que ya se tienen |
| Devolución | Monto solicitado · estado | Descripción; fecha y creador; número |
| Comprobación | Monto depositado · estado | Monto comprobado; receptor; descripción; creación y vencimiento; número |
| Colaborador | Iniciales y nombre · "Yo" en la propia | Correo y tipo de cuenta. Si está desactivado, lleva la etiqueta "Inactivo"; hoy solo se nota porque el amarillo se vuelve gris |

Los botones que no aplican se ven apagados, en el mismo lugar de siempre. El esqueleto de carga copia la forma nueva.

### Listas

La paginación es una línea al final ("Encontrados 22", página y flechas), sin borde. El botón flotante mide 56, y la lista deja espacio al final para que no tape la última tarjeta.

### Filas de menú

`FilaOpcion` deja de ser una tarjeta por fila. Las filas de una sección comparten una tarjeta y se separan con una línea. Se usa en el menú lateral, Mi cuenta, Vincular y Acerca de. "Zona de peligro" lleva el título en rojo.

## Cómo queda cada pantalla

| Pantalla | Cambio además de colores y tarjetas |
|---|---|
| Inicio | Mes a la izquierda y flechas a la derecha. Tres tarjetas: total facturado con emitidas, fallidas y pendientes; créditos con su punto de color; y actividad, que llena el resto de la pantalla |
| Facturación, Devoluciones, Comprobaciones | Chips, tarjetas y paginación nuevas |
| Detalles de devolución y comprobación | Un resumen arriba con el mismo orden de la tarjeta; abajo, la lista de facturas |
| Equipo | Chips y tarjetas nuevas; se conserva deslizar para eliminar |
| Menú lateral y Mi cuenta | Filas agrupadas |
| Tarjetas del usuario | La tarjeta de crédito no cambia; se aprobó en la etapa A |
| Tienda y Cupones | Tarjetas sin borde y precio como dato principal; "Comprar" es el único amarillo de cada una |
| Login y registro | Conservan panal, logo y animación. Cambian el fondo y los campos |
| Captura | Fondo, tarjetas y encabezado. No se mueve ningún control ni las fotos |
| Cámara y visores | Sin cambio: fondo oscuro fijo |
| Ventanas y avisos | Esquina y colores nuevos; mismo contenido. Sin línea bajo el título ni adornos amarillos. El aviso breve pasa a ser una tarjeta con ícono |
| Registrar cuenta fiscal | Una tarjeta por opción, manual y QR, que se toca completa |

## Etapas

Beto prueba cada una en el celular, en claro y en oscuro, antes de seguir con la siguiente.

1. **Base:** colores, splash, tarjeta, etiquetas, encabezado, barra de pestañas y cuenta fiscal. Se nota en toda la app desde el primer día.
2. **Inicio.**
3. **Listas:** filtros, tarjetas, paginación y detalles. Empieza por Facturación; con ella aprobada, siguen las otras.
4. **Menú, perfil, tienda y cupones.**
5. **Acceso, captura y ventanas.** Al final, se borran los estilos y colores sin uso.

La rama es `feat/renovar-diseno` y se integra en `release2.5` al terminar las 5: a medias, la app mezclaría dos estilos. Los arreglos de producción se hacen en `release2.5` y se traen a la rama.

## Cómo se comprueba

- `DisenoEmparejadoTests` sigue activa: ninguna pantalla escribe medidas ni colores a mano.
- Prueba nueva para la lista de meses: orden, cambio de año, y que un filtro guardado con el formato de hoy se lea bien.
- En cada etapa se compila Android e iOS, y se revisa en el celular: claro y oscuro, pantalla de 360 de ancho, letra grande del sistema y teclado abierto.
- La Muestra de diseño (Acerca de, con el modo desarrollador) se actualiza con cada componente.

## Riesgos

- **El color de fondo está escrito en varios lugares.** Además de `Colors.xaml`, está en `AppShell.xaml.cs`, `CustomShellRenderer.cs`, los dos `colors.xml` de Android, el splash del `.csproj`, y las barras de estado de `PaginaLogin` y `PaginaCargando`. Si uno se queda atrás, se ve un salto al abrir la app. En iOS, el splash usa el color del sistema y no cambia: hay que revisar que el paso al fondo nuevo no se note.
- **Tarjeta blanca sobre fondo casi blanco.** Sin borde, puede perderse en pantallas con poco brillo. Si pasa en la prueba de la etapa 1, se oscurece un poco el fondo claro.
- **Más consultas al servidor,** porque cada chip busca al elegirse. Las listas ya descartan una respuesta si llegó otra búsqueda después.
- **Animación de créditos tras una compra.** Usa los elementos de la tarjeta de Inicio; se adapta en la etapa 2 y hay que probarla.
- **Íconos rellenos descentrados.** Algunos vienen cargados a la izquierda en la fuente y se nota dentro de una forma chica, como la cápsula de las pestañas. Se revisan uno por uno.
