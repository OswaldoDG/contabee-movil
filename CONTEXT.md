# ContaBee Movil: estado actual

> Solo lo vigente, máximo 100 líneas. Lo resuelto se borra (queda en `git log`) y lo que deba durar va en `.claude/rules/`.

**Actualizado:** 2026-12-23 | **Versión en el proyecto:** 2.5.17 (75) | **Rama de release activa:** `release2.5`

## En curso

### Limpieza y estructura para IA
- `chore/limpieza-raiz`: se quitaron herramientas instaladas, código, recursos y estilos sin uso. Android compila; falta compilar iOS en GitHub y probar la app.
- `chore/estructura-ia` (sale de la anterior): esta documentación y las reglas por tema.
- Siguiente: unificar pantallas gemelas y dividir `PaginaCaptura`.

### Restauración de compras (`fix/restaurar-compras-rfc`)
- La app acreditaba al RFC seleccionado y no al que compró. Corregido y con pruebas de la regla.
- **Falta probar con compra real**, en Android y en iOS: comprar con un RFC, cerrar la app antes de que acredite, cambiar de RFC y volver a abrir.

### Compartir créditos entre RFC (en `release2.5`, sin publicar)
- Interruptor en Mi cuenta → Preferencias, visible solo si el usuario es primario de 2 o más RFC activos. El backend suma los saldos; la app muestra lo que llega.
- La Tienda queda solo para el usuario primario.
- **Requiere publicar antes el backend** de la rama `CreditosMultiRFC`.
- Falta probar: iOS, y autoservicio y colaboración con capturas reales.

### Invitar por correo (en `release2.5`)
- Menú lateral → Invitar; hasta 3 correos. Depende de la rama `RecomendarPorCorreo` del backend.
- Detalles menores: el log no guarda el folio del error 500, y un espacio accidental parte la fila.

## Por corregir en la app

- `PaginaCaptura`: el `catch` del envío muestra un toast, pero no deja log.
- `PuedeSerUrgente` usa la hora del celular, no la hora central.
- Las preferencias `captura_*` son por dispositivo, no por usuario. Propuesta: agregar el id de usuario a la clave.
- `DisplayAlert` en `CrearComprobacionPopup` y `ActualizarComprobacionPopup`; `Debug.WriteLine` en `SolicitudTokenViewModel`, `CambiarContrasenaPage` y `AppStateService`.
- `MotivoEstado.ErrorPortal` no tiene texto propio y sale como error genérico.
- El `.csproj` tiene 7 entradas `MauiXaml Update` duplicadas; son inofensivas.

## Por probar en dispositivo

- Precarga, caché y esqueletos con el servidor dormido (más de 5 minutos sin uso).

## Pendiente en publicación

- Subir `mapping.txt` a Google Play para poder leer los cierres de la app.
- Confirmar un `full-release` completo desde GitHub Actions.

## Pendiente en el backend

Anotado entre julio y octubre de 2026; confirma antes de asumir que sigue igual.

- `ServicioDevolucion.ActualizaEstadoDevolucion`: `Admitida` pone fecha de cierre y no debería.
- `ServicioComprobacion.ActualizaEstado`: sobrescribe la fecha "Vence" que capturó el usuario.
- Los filtros por enumeración con varios valores se ignoran sin avisar.
- Precios que parecen mal capturados: `AUTOSERVICIO50` en Google, `COLABORACION250` y `BIENVENIDA15`.

## Parche temporal vigente

**Certificado de `apidev` en Android 10 y 11.** El servidor entrega la cadena incompleta. Se agregó la raíz R46 a la app, solo para `*.contabee.mx`. Cuando `openssl s_client -showcerts` muestre el tramo R46 → USERTrust, quita el `.pem`, `network_security_config.xml` y su atributo en `AndroidManifest.xml`. `ConHandlerNativo()` se queda.

## Ideas sin fecha

- **Revisión automática en GitHub** (pospuesta el 2026-12-23): en cada PR y push a `release2.5`, correr `dotnet test ContaBeeMovil.Tests` y compilar Android. Sin firmas, sin publicar y sin iOS, que tarda más.
- Widget de captura para iOS (requiere Swift y WidgetKit).
- Migrar todos los íconos a Material Symbols, si convence en las 3 pestañas donde ya se usa.
- Si el servidor dormido sigue molestando, mantener una réplica encendida en horario laboral.
