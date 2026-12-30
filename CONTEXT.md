# ContaBee Movil: estado actual

> Solo lo vigente, máximo 100 líneas. Lo resuelto se borra (queda en `git log`) y lo que deba durar va en `.claude/rules/`.

**Actualizado:** 2026-12-29 | **Versión en el proyecto:** 2.5.17 (75) | **Rama de release activa:** `release2.5`

## En curso

### Limpieza y estructura para IA
- Integrado en `release2.5` (PR #86). Compila en Android y iOS, y está probado en celular.
- Siguiente: unificar pantallas gemelas y dividir `PaginaCaptura`.

### Emparejar el diseño (en `release2.5`)
- Etapa A: mismos tamaños, colores y componentes en toda la app, sin cambiar el estilo. Spec aprobado: `docs/specs/2026-12-28-emparejar-diseno.md`.
- Las 6 etapas están integradas, sin publicar.
- Etapa B, renovar la imagen: en `feat/renovar-diseno`, **en pausa desde el 2026-12-29**. Spec aprobado: `docs/specs/2026-12-29-renovar-diseno.md`. Las 5 etapas están hechas y revisadas en Android. Falta:
  - iOS: repasada completa en claro y oscuro, y que "Comprar" quede alineado en la Tienda.
  - Login con los campos vacíos, "Confirmar registro", la ventana de actualización y los avisos en oscuro.
  - Una compra, con su animación de créditos.
  - Gráfica de Inicio: una vez salió cortada abajo (sin 0, 1 ni días) al abrir la app y no se repitió. Quizá no se ajusta cuando llega el aviso de cupones; sin causa confirmada.
  - Integrarla en `release2.5` cuando Beto lo pida.

### Restauración de compras
- La app acreditaba al RFC seleccionado y no al que compró. Corregido y con pruebas de la regla.
- Probado en iOS con compras de sandbox. **Falta la misma prueba en Android antes de publicar:** comprar con un RFC, cerrar la app antes de que acredite, cambiar de RFC y volver a abrir.

### Compartir créditos entre RFC (en `release2.5`, sin publicar)
- Interruptor en Mi cuenta → Preferencias, visible solo si el usuario es primario de 2 o más RFC activos. El backend suma los saldos; la app muestra lo que llega.
- La Tienda queda solo para el usuario primario.
- **Requiere publicar antes el backend** de la rama `CreditosMultiRFC`.
- Falta probar: iOS, y autoservicio y colaboración con capturas reales.

### Invitar por correo (en `release2.5`)
- Menú lateral → Invitar; hasta 3 correos. Depende de la rama `RecomendarPorCorreo` del backend.
- Detalles menores: el log no guarda el folio del error 500, y un espacio accidental parte la fila.

## Por corregir en la app

- `PaginaCaptura`: si falla el último paso del envío (completar el lote), el usuario no recibe ningún aviso; solo queda en el log.

## Por probar en dispositivo

- Un error temporal del servidor ya no cierra la sesión: conserva los datos y avisa. Al vincular, salir con "atrás" detiene la espera, y salir de la app a mandar el código no la detiene.
- En Android, salir de una pantalla con el teclado abierto y cambiar de tema: las pestañas no deben quedar debajo de los botones del sistema.
- Urgente después de las 20:00, avisos de validación en comprobaciones y preferencias de captura al cambiar de usuario.
- Con el servidor dormido (más de 5 minutos sin uso): precarga, caché y esqueletos; abrir sin internet y reconectar; Invitar y Eliminar cuenta; Acerca de.
- Actualización en segundo plano: dejar la app más de 2 minutos y volver a cada pestaña (sin esqueleto y sin perder el scroll), Equipo al agregar o eliminar un usuario, Cupones y Mis Créditos sin internet, y la animación de créditos tras una compra.
- Captura con los dos tipos de crédito: elegir Autoservicio, tomar una foto y confirmar que sigue elegido.

## Pendiente en publicación

- Subir `mapping.txt` a Google Play para poder leer los cierres de la app.
- Confirmar un `full-release` completo desde GitHub Actions.

## Pendiente en el backend

Anotado entre julio y octubre de 2026; confirma antes de asumir que sigue igual.

- `ServicioDevolucion.ActualizaEstadoDevolucion`: `Admitida` pone fecha de cierre y no debería.
- `ServicioComprobacion.ActualizaEstado`: sobrescribe la fecha "Vence" que capturó el usuario.
- `TareasPeriodicasTranscript.PriorizarUrgentesAsync`: pone la fecha actual a los urgentes, pero la cola atiende primero la más antigua, así que los manda al final. El pod lo hace al revés (`Urgente = 0`). Revisado en código el 2026-12-28; falta confirmarlo con el servidor.
- `ExtensionesBusquedaLotes.BusquedaLotesSQL`: devuelve `TerminacionMedioPago` siempre vacío, porque `tscript$VistaLotePaginas` no trae esa columna. La tarjeta de factura ya muestra los dígitos en cuanto lleguen. Revisado en código el 2026-12-29.
- `ActualizaComprobacion.Cierre` no acepta vacío: una comprobación sin vencimiento no se puede editar sin ponerle uno, y la app lo pide.
- Los filtros por enumeración con varios valores se ignoran sin avisar.
- Precios que parecen mal capturados: `AUTOSERVICIO50` en Google, `COLABORACION250` y `BIENVENIDA15`.

## Parche temporal vigente

**Certificado de `apidev` en Android 10 y 11.** El servidor entrega la cadena incompleta. Se agregó la raíz R46 a la app, solo para `*.contabee.mx`. Cuando `openssl s_client -showcerts` muestre el tramo R46 → USERTrust, quita el `.pem`, `network_security_config.xml` y su atributo en `AndroidManifest.xml`. `ConHandlerNativo()` se queda.

## Ideas sin fecha

- **Revisión automática en GitHub** (pospuesta el 2026-12-23): en cada PR y push a `release2.5`, correr `dotnet test ContaBeeMovil.Tests` y compilar Android. Sin firmas, sin publicar y sin iOS, que tarda más.
- Widget de captura para iOS (requiere Swift y WidgetKit).
- Migrar todos los íconos a Material Symbols, si convence en las 3 pestañas donde ya se usa.
- Arranque de los servicios: tarda unos 30 s (medido el 2026-12-28). Opciones en el backend: sacar las migraciones del arranque, aligerar la imagen o mantener una réplica encendida en horario laboral.
