# ContaBee Movil — Contexto acumulado

> Este archivo se actualiza al final de cada conversación relevante.  
> Formato: sección más reciente arriba. Incluir fecha, qué se hizo, qué quedó pendiente.

---

## 2026-12-23 — Compartir créditos entre RFC (release2.5)

- Interruptor **Compartir créditos** en Mi cuenta → Preferencias (`MiCuentaPage`). Solo aparece si el usuario es primario de 2 o más RFC activos. Encender → `POST licenciamiento/compartir-creditos` con los tres tipos en `true`; apagar → `DELETE`. El estado se lee del servidor (`DtoLicenciamiento.creditosCompartidos`).
- El backend suma los saldos: la app solo muestra lo que llega. Un RFC con saldo negativo baja el total compartido.
- **Tienda solo para el primario:** `AppState.PuedeComprarCreditos` oculta la Tienda del menú, valida antes de abrir el cobro de Google/Apple (el RFC se puede cambiar dentro de la Tienda) y cambia el aviso "sin créditos" de Reembolsos y Comprobaciones. El backend ya rechazaba esas compras.
- **Swagger:** `ServicioCRM.json` editado **a mano** (rutas, `CreditosCompartidosDto` y `nullable` en `Respuesta.error`, ver `CLAUDE.md`). Se pierde si se re-descarga antes de que el back mergee.
- Requiere el backend de la rama `CreditosMultiRFC` publicado antes que la app.
- Probado en local (Moto G24, Samsung A05 y emulador): encender/apagar, vinculados, RFC nuevo, Tienda oculta y captura con crédito tomado de otro RFC. Sin probar con capturas reales: autoservicio y colaboración. iOS sin probar.

## 2026-11-30 — Crash al arrancar en iOS 2.5.16 (73): adopción de UIScene (fix en 2.5.17 (74), rama `release2.5`)

- **Causa:** CI (`build-ios.yml`) compila con Xcode 27 y el Info.plist no tenía `UIApplicationSceneManifest`. Con el SDK de iOS 27 UIKit mata la app antes de llegar a nuestro código (`__UIApplicationEvaluateRuntimeIssueForNoSceneLifecycleAdoption`). Con Xcode 26.x es solo una advertencia, por eso los builds locales sí abren.
- **Fix:** `Platforms/iOS/SceneDelegate.cs` (`MauiUISceneDelegate`) + manifiesto en `Info.plist` (`__MAUI_DEFAULT_SCENE_CONFIGURATION__`, sin multi-escena).
- **Deep links:** con escenas iOS ya no llama a `AppDelegate.OpenUrl` ni pasa la URL en `launchOptions`. El manejo de `contabee://` (deep links + Share Extension) se movió a `SceneDelegate.WillConnect` (arranque en frío) y `SceneDelegate.OpenUrl` (desde background). Ojo: en MAUI 10.0.60 el override es `bool OpenUrl(UIScene, NSSet<UIOpenUrlContext>)`.
- **Verificado (2026-11-30):** la 2.5.17 (74) de TestFlight (CI, Xcode 27) abre; deep links y Share Extension funcionan.
- **Pendiente:** enviar a revisión (pedir revisión acelerada). MacCatalyst no se tocó.

## 2026-11-26 — Invitar por correo (release2.5, sin push)

- Menú lateral → **Invitar** (`Pages/Invitar/InvitarPage`), oculto en modo degradado. 1–3 filas `Entry` (BindableLayout + `FilaCorreo`) con ✓ si es válido, borde rojo + mensaje si no, contador "n de 3", botón fijo abajo. Pegar una lista (o "Nombre <correo>") reparte en filas sin repetidos. Llama `POST usuario/invitar/email` (back: rama `RecomendarPorCorreo`, que también limita a 3).
- `Helpers/CorreosInvitacion`: separar/validar con el mismo criterio que el back (`Maximo = 3`).
- Probado E2E en local (2026-11-27) con MailerSend falso: invitación, cupón heredado de distribuidor y canje al confirmar.
- **Swagger:** ruta `/usuario/invitar/email` agregada **a mano** en `ServicioIdentidad.json`. Si se re-descarga antes de que el back mergee, se pierde.
- Errores: mensaje fijo por `HttpCode` (400/503/otro), no `Error.Mensaje` (sale del texto crudo de `ApiException`).
- Pendientes menores: log no guarda folio del 500; espacio accidental parte la fila.

## 2026-10-23 — Modo simple (solo Inicio y Facturación)

- `AppState.ModoSimple` (persistido). Interruptor en **Mi cuenta → Preferencias** (`MiCuentaPage`, con descripción de qué oculta y cuándo vuelve solo a completo); al activarlo regresa al menú anterior y `MainTabbedPage` cambia a Inicio. Se probó en el menú lateral y se movió a petición de Beto. `MainTabbedPage.TabVisible(i)` decide visibilidad (2-3 ocultas en simple; Equipo además con las reglas previas); `SimpleTabBar.SetTabVisible(i, v)` reemplaza a `SetEquipoVisible`. La precarga no pide las pestañas ocultas; al pasar a completo precarga las que reaparecen.
- **Por defecto:** `true` solo al registrarse desde la app (`RegistroViewModel`); usuarios existentes quedan en completo. Persiste por dispositivo (no se resetea al cerrar sesión).
- **Cambio automático a completo** (`EvaluarModoCompleto`, con toast): cuando aparece una señal **nueva** respecto a la última vista — créditos de Colaboración > 0, `MisUsuarios.Count > 1` (equipo), o alguna cuenta `Secundaria` (vinculado, p. ej. al terminar "Vincularme"). Solo transiciones: quien regresa a simple a propósito no es devuelto a completo en cada recarga.
- Decisiones (Beto): Tienda completa en ambos modos; "Mi Equipo" en Captura ya depende de los créditos; "Vincularme" se queda. No hay deep links a reembolsos/comprobaciones, así que esa señal no aplica.

## 2026-10-23 — Detalles instantáneos + catálogo de Tienda persistente

- **Detalles (reembolso/comprobación):** la lista pasa el objeto (`["devolucion"]` / `["comprobacion"]`) → `ApplyQueryAttributes` pinta el encabezado al instante; `CargarDetalleAsync` lo actualiza y pide las capturas relacionadas **en paralelo** (antes en serie, dependían de `_devolucion`; ahora de `_devolucionId`). El selector de estado solo se rearma si el estado cambió (no se le resetea al usuario). Sin objeto (otra ruta) funciona como antes.
- **Tienda:** catálogo guardado con `CacheConsultas` (`Tienda`, `Guid.Empty`). Arranque en frío → pinta el guardado mientras pide el del servidor (`_refrescoCatalogo`). **La compra espera el catálogo fresco** (`AsegurarCatalogoFrescoAsync`, reintenta 1 vez; sin él no compra) y busca el producto en ese (`BuscarProductoEnCatalogoFresco`), porque de ahí sale el precio registrado. **No se repinta** al llegar el fresco: pintar llama a billing (`ServicioIAP` conecta/desconecta sin candado) y podría cruzarse con una compra o la reconciliación. Productos nuevos aparecen en la siguiente apertura.

## 2026-10-23 — Invalidar caché tras modificar datos

- `CacheConsultas.Invalidar(pantalla)`: borra todas las entradas de esa pantalla para la cuenta fiscal actual (todos los filtros). Constantes `CacheConsultas.Dashboard/Facturacion/Devoluciones/Comprobaciones` usadas al construir **y** al invalidar las claves.
- Se llama tras: crear reembolso/comprobación (lista), y en los detalles vía `PaginaDevoluciones/PaginaComprobaciones.MarcarListadoModificado()` (editar, eliminar, cambiar estado, entidad no encontrada, asociación inactiva) — reemplaza el `PendienteActualizarListado = true` directo. Enviar captura invalida Facturación. **El Home no se invalida** a propósito: sus números se corrigen en su lugar y sin caché se taparía con el spinner.
- Cambio de cuenta fiscal (`InvalidarConsulta`) sigue usando la bandera directa: **no** borra caché, para que la cuenta nueva pinte al instante.
- La búsqueda por Id tras crear ya no se cachea (`_cachearBusqueda`, igual que Facturación).
- Lo que no cubre: cambios hechos en el servidor por otros (CFDI emitido, otro usuario del equipo) → solo los corrige la recarga en segundo plano.

## 2026-10-21 — Play: "ya no es compatible" en celulares de 32 bits

- **Causa:** desde .NET 10 el default de RIDs de Android ya no incluye `android-arm` (32 bits). El csproj solo lo pedía en **Debug** → desde VS funcionaba, pero el AAB de producción salía con `arm64-v8a` + `x86_64` y Play marcaba incompatibles los equipos con Android de 32 bits. Detectado en un **Moto E20** (Android 11, `abilist = armeabi-v7a,armeabi`).
- **Fix:** `<RuntimeIdentifiers>android-arm;android-arm64;android-x64</RuntimeIdentifiers>` en el PropertyGroup de Release Android. `packages.android.lock.json` regenerado (solo agrega la sección `android-arm`); `restore --locked-mode` como CI pasa. AAB local de verificación: `armeabi-v7a`, `arm64-v8a`, `x86_64` (70 MB; Play entrega a cada equipo solo su arquitectura).
- **Pendiente:** subir versión nueva y probar en el Moto E20 desde la pista interna. La versión publicada sigue sin ser compatible con esos equipos hasta entonces.

## 2026-10-20 — Calentamiento sin /diagnostico

- `ServicioSalud.PingCalentamientoAsync` ya solo pega en paralelo a `/health` de identity, crm, transcript y ecommerce (`Endpoints()`). Se quitó `{transcript}/diagnostico`: en el back (`ServicioDiagnostico`) recorre los hosts de Consul **en serie**. ⚠ Los pods internos (solo en Consul, sin URL pública) ya no se despiertan desde la app; si la primera llamada que los usa vuelve a tardar, regresar `/diagnostico` o pedir mínimo de réplicas.

## 2026-10-20 — Orientación bloqueada en vertical (Android + iPhone)

- `MainActivity`: `ScreenOrientation.Portrait`. iOS `Info.plist`: `UISupportedInterfaceOrientations` solo Portrait; **iPad se dejó libre** (`~ipad` intacto) para no perder multitarea/Split View.
- Android 16+ ignora el bloqueo en pantallas grandes → ahí puede rotar. Pendiente si hace falta: en `ActividadView.xaml` el Grid del Home tiene `HeightRequest` atado al alto del `ScrollView`, por eso en horizontal no hay scroll; cambiar a `MinimumHeightRequest` lo arregla.

## 2026-10-20 — Precarga de listados + carga progresiva (ocultar arranque en frío ~15 s)

- **Precarga:** `MainTabbedPage.OnAppearing` → `PrecargarListadosAsync()` (1.5 s después, para dejar pasar al Home) llama `PrecargarAsync()` de Facturación, Devoluciones y Comprobaciones: buscan con sus filtros guardados en segundo plano. Cada una no hace nada si ya tiene consulta, está cargando, tiene recarga pendiente, está offline o no hay cuenta (evita el popup selector). ⚠ Las páginas de lista son contenido reparentado en `MainTabbedPage`: su `OnAppearing` **no** corre, por eso la precarga sale de ahí.
- **Cambio de comportamiento:** Facturación ahora muestra resultados al abrir la pestaña (antes esperaba a "Buscar").
- Devoluciones y Comprobaciones ya tienen la misma caché de página 1 + guardia de versión que Facturación (`AplicarResultado` recalcula RFC/nombres sobre la respuesta cruda).
- **`Views/EsqueletoListaView`** (nuevo): `Activo` → 6 tarjetas grises pulsantes. Usado en `ResultadosListaView` (overlay ahora opaco `Accent1`: el esqueleto sustituye la lista; aplica también a Equipo y a las capturas de los detalles). Se probaron mensajes progresivos por tiempo (3 s "Conectando…", 8 s mascota "Despertando el servidor") y **Beto los descartó**: no convencieron. El Home conserva su spinner original.
- **Ajuste (feedback de Beto):** con caché la lista cambiaba al instante y parecía que el toque no hizo nada → ahora el esqueleto sale **siempre** al menos `CacheConsultas.PausaVisual` (400 ms) antes de pintar la caché; la consulta arranca en paralelo, no se retrasa. Home: el indicador del pull-to-refresh se apaga a los 800 ms (o antes si responde) y la recarga sigue en silencio; antes giraba los ~15 s del arranque en frío y "se veía que algo andaba mal".
- Pendiente: Beto prueba en dispositivo con el API dormido (>5 min sin uso).

## 2026-10-19 — Facturación: misma caché (página 1) + helper compartido

- Nuevo `Helpers/CacheConsultas.cs`: `Clave(pantalla, cfid, consulta)` (SHA-256 del JSON de la búsqueda), `Leer<T>`, `Guardar<T>`, `Limpiar()`. Lleva un índice de claves (Preferences no enumera): poda FIFO a 60 entradas y `Limpiar()` se llama en `CoordinadorSesion.CerrarSesionAsync` (datos fiscales no se quedan en el teléfono tras logout). El Dashboard ya usa el helper.
- `FacturacionPage.EjecutarBusqueda`: solo **página 1** de cada combinación de filtros se cachea. Con caché: se pinta y no sale el overlay; error con caché → sin `AlertaPopup`, solo log. No se cachean las búsquedas de un solo uso (`CrearBusquedaPorProceso`, `CrearBusquedaPorFechaCreacion`).
- Guardia de versión (`_versionBusqueda`): respuesta de un filtro/página/cuenta anterior se guarda pero no se pinta. `InvalidarConsulta` la incrementa.
- Facturación **no consulta sola** al abrir la pestaña (espera Buscar / regreso de Captura / cambio de cuenta); eso no se cambió.
- **Siguiente:** Devoluciones y Comprobaciones (ahí la proyección de RFC/nombre se recalcula sobre la respuesta cruda cacheada).

## 2026-10-19 — Home: Resumen de actividad muestra caché y refresca en segundo plano

- `DashboardViewModel`: caché **por cuenta fiscal + mes** (vía `CacheConsultas`, JSON con resumen + `SinActividad` + fecha). Siempre se pinta primero lo cacheado y después se consulta sin spinner; el spinner solo sale si esa cuenta/mes no tiene caché. Si los datos tienen menos de 2 min (y no es forzado), no se consulta.
- Forzar (cambio de cuenta, `PendienteActualizar`, Reintentar, pull-to-refresh) **ya no borra la caché**: solo salta la ventana de 2 min.
- Error con caché en pantalla → se conserva, solo log. Sin caché → panel de error como antes.
- Guarda de carrera: si el usuario cambió de mes/cuenta durante la consulta, la respuesta solo se guarda, no se pinta. Se deduplican cargas en vuelo de la misma clave (al cambiar de cuenta llegan dos).
- Las claves viejas `Dashboard_Actividad_*` quedan huérfanas (inofensivas). Créditos ya salían al instante (`AppState.Licenciamiento` persiste).
- **Siguiente:** mismo patrón en Facturación, Devoluciones y Comprobaciones. Pendiente: Beto prueba en dispositivo.

---

## 2026-10-15 — Calentamiento de pods del API (Azure scale-to-zero)

- Azure apaga los pods tras ~5 min sin tráfico. La primera llamada encadena arranques en frío en serie (identity → crm → …), así que las esperas son largas pero no hay errores.
- `ServicioSalud.IniciarCalentamiento()` / `DetenerCalentamiento()`: ping en paralelo a los 4 `/health` + `{transcript}/diagnostico` (despierta también los pods internos vía Consul). Corre al instante y luego cada 4 min mientras la app está al frente. Usa un cliente HTTP sin `AuthHandler` (no toca el interruptor), timeout de 60 s y throttle por OnSleep/OnResume seguidos. Se conecta en `App.OnStart`/`OnResume` y se detiene en el nuevo `OnSleep`.
- **Distinguir "tarda" de "no responde"** (`AuthHandler`): el banner "No pudimos conectar" ya no sale con el primer fallo, solo cuando abre el `InterruptorApi` (3 fallos consecutivos). Antes, un 5xx suelto en un arranque en frío lo prendía y la siguiente respuesta buena mostraba un toast "Servicio restablecido" falso. Los GET se reintentan ante 502/503/504 o error de conexión (esperas de 2 y 5 s). Una respuesta de más de 8 s se loguea como `Respuesta lenta`.
- Timeouts: API 100 → 180 s (`timeoutApi` en MauiProgram; el ingress de Azure corta a 240 s), refresh de token 15 → 45 s.
- Log `[Salud] Calentamiento: ruta código ms…` para medir.
- **Menos llamadas (caché):**
  - Tarjetas: al reanudar solo se vuelven a pedir si pasaron más de 30 min o hay cambios pendientes. Antes era un GET a crm en cada `OnResume`, incluido volver de la cámara.
  - Cupón de bienvenida del Dashboard: se pide como mucho cada 30 min. Se fuerza con `CuponesVersion` (también al registrar un cupón por código), al cambiar de cuenta fiscal o con pull-to-refresh.
  - Catálogo de la Tienda: caché estática de 1 h.
  - Sin caché a propósito: licencia/créditos y listados. Pendiente: Beto prueba en dispositivo. Si sigue lento, la solución de raíz es infra (mínimo 1 réplica en horario laboral).

---

## 2026-10-12 — SDK 10.0.401 y Action de release

- `global.json` fija SDK 10.0.401 y workload set 10.0.401.1; los lockfiles de Android, iOS y solución se regeneraron. Los restores de release para Android e iOS pasan en `--locked-mode`.
- El workload iOS 27.0.10722 requiere Xcode 27.0; `build-ios.yml` usa el runner `xcode-27` y selecciona `/Applications/Xcode_27.app`.
- Android Release compiló localmente con 0 errores y generó AAB y `mapping.txt` con R8. Pendiente comprobar build firmado de iOS en GitHub Actions y probar la app en dispositivo. Incluir `Platforms/Android/R8Ofuscacion.targets` (todavía sin seguimiento en Git) al enviar estos cambios.

---

## 2026-10-12 — Cierre de la app al leer QR fiscal

- Logcat mostró `MauiContext should have been set on parent` en `QRPage.OnDisappearing`: se quitaba el lector del `Grid` después de desconectar su handler. También hubo cierres por `PopModalAsync` duplicado.
- `QRPage` ya no quita el lector del `Grid` al cerrar; limita el procesamiento a un QR y protege el cierre del modal contra llamadas simultáneas.
- Android Debug compiló con 0 errores usando SDK 10.0.401. Pendiente prueba de escaneo en dispositivo por Beto.

---

## 2026-10-09 — Avisos de Google Play en Android (rama `fix/android-produccion`, desde `release2.5`)

- **Edge-to-edge (aviso):** `EdgeToEdge.Enable(this)` en `MainActivity.OnCreate` antes de `base.OnCreate`. MAUI 10 ya aplica insets. Pendiente probar en Android ≤14.
- **APIs obsoletas `setStatusBarColor`/`setNavigationBarColor` (aviso):** vienen de la librería Material de Google (`BottomSheetDialog`, `EdgeToEdgeUtils`, `SheetDialog`), no de nuestro código; siguen en Material 1.14.0.6. Sin acción.
- **Optimización DEX < 25% ofuscación (obligatorio, feb 2027):** R8 activado en Release + `R8Ofuscacion.targets` (ver CLAUDE.md). Build local: DEX 20 MB → 8.8 MB, 76% clases ofuscadas.
- **Pendiente:** Beto prueba AAB Release en track interno (IAP, cámara/QR, OCR, widget, deep link, share, popups, tema). Fase 5: subir `mapping.txt` a Play en `upload-google-play.sh` y como artefacto de CI.

---

## 2026-10-07 — Filtro "Todos" de Devoluciones/Comprobaciones solo traía el primer estado

**Causa:** la UI mandaba `Estado Igual [todos los valores]`; el back (`ExtensionesFiltro.CondicionEnumeracion`) solo evalúa `Valores[0]` → "Todos" = solo Creada / solo Abierta. **Fix UI:** con "Todos" ya no se manda filtro `Estado` (`FiltrosDevolucionesView`, `FiltrosComprobacionesView`). Además: badge de estado en `DetalleComprobacionPage` y toast de éxito al cambiar estado en ambos detalles.

**Pendiente back (`contabee-transcript-backend`), no corregido aún:**
- Transiciones de estado sin validar en el back (la máquina de estados solo vive en la UI).
- `ServicioDevolucion.ActualizaEstadoDevolucion`: `Admitida` pone `Cierre = UtcNow` (debería ser `null`).
- `ServicioComprobacion.ActualizaEstado`: sobrescribe `Cierre` (= "Vence" capturado por el usuario) al cambiar estado; reabrir lo deja en `null`.
- Ambos: validación `creador != u || validador/receptor != u` exige ser ambos; probablemente debería ser `&&`.
- Enum + varios valores en filtros se ignora sin error (soportar `IN` o rechazar).

---

## 2026-10-06 — Error SSL con apidev en Android viejos: parche temporal en la app

**Síntoma:** en Android 10/11, toda llamada a `apidev.contabee.mx` fallaba con `The SSL connection could not be established`; `api.contabee.mx` funcionaba. **No era TLS** (apidev acepta TLS 1.2 con AES-GCM/ChaCha20).

**Causa:** `apidev` entrega la cadena incompleta (dominio → ZeroSSL CA 2, que cuelga de **Sectigo R46**). Android viejo no trae la raíz R46; producción sí manda el cruzado R46 → USERTrust, que esos equipos sí conocen. Se le pidió al encargado del deployment corregir la cadena del servidor.

**Parche (probado por Beto: 2 Android viejos + 1 reciente OK):**
- `Platforms/Android/Resources/raw/sectigo_public_server_auth_root_r46.pem` (raíz oficial, SHA-256 `7B:B6:47:A6…5A:06`) + `Resources/xml/network_security_config.xml` que la agrega como confiable **solo para `*.contabee.mx`**, sin quitar las del sistema. Referenciado en `AndroidManifest.xml`.
- ⚠ **El XML solo no bastó:** desde .NET 9, `AddHttpClient` usa `SocketsHttpHandler` (pila administrada), que **ignora** `network_security_config`. Se agregó `ConHandlerNativo()` en `MauiProgram` que, solo en Android, pone `AndroidMessageHandler` como handler primario de los 5 clientes de la API.

**Pendiente:**
- Cuando `apidev` entregue la cadena completa (verificar con `openssl s_client -showcerts`: debe aparecer el tramo R46 → USERTrust como en producción), **quitar** el `.pem`, el XML y el atributo del manifest. `ConHandlerNativo()` puede quedarse (handler nativo es lo recomendado en Android), o quitarse si da problemas.
- No cubre Android 6 (ignora `network_security_config`); se aceptó porque no se espera esa base de usuarios.

---

## 2026-09-11 — Pipeline móvil unificado y limpieza final

**Etapa de unificación y reorganización: completada.**

**Hecho:**
- `.github/workflows/mobile-release.yml` quedó como único punto de entrada manual. Permite seleccionar `android`, `ios` o `android-ios` y ejecutar `build`, `build-upload`, `validate-existing`, `submit-existing` o `full-release`.
- El pipeline aplica barreras entre etapas: cuando se seleccionan ambas plataformas, los dos builds deben terminar correctamente antes de cualquier carga; las dos cargas antes de validar; y las dos validaciones antes de enviar a revisión.
- El proceso permanece exclusivamente manual. Las operaciones que envían a revisión exigen escribir exactamente `PUBLICAR` como autorización explícita del proceso que conduce a la publicación.
- `build-android.yml` y `build-ios.yml` se conservan únicamente como workflows internos mediante `workflow_call`; ya no tienen ejecución manual.
- Se eliminaron los orquestadores reemplazados `.github/workflows/release-mobile.yml` y `.github/workflows/submit-store-review.yml`.
- Todos los scripts del pipeline se organizaron bajo `scripts/release/`. Los workflows invocan solamente `scripts/release/mobile-release.sh`, que distribuye cada operación al script especializado de la plataforma.
- El envío completo espera hasta aproximadamente 30 minutos a que Apple termine de procesar el IPA antes de validar el candidato para revisión.
- La publicación final sigue controlada: Google usa Managed Publishing y Apple crea la versión con liberación manual después de la aprobación.

**Verificación:**
- Sintaxis Bash, YAML, permisos ejecutables, referencias internas y `git diff --check` verificados localmente.
- Sólo `mobile-release.yml` conserva `workflow_dispatch`.
- Primera ejecución de la Action reorganizada exitosa con `build / android-ios`: ambos paquetes firmados se generaron correctamente y la barrera conjunta terminó en verde.

**Pendiente:**
- Probar `full-release` con la siguiente versión real de la app. No reutilizar `2.5.11 (67)`, porque ese build ya fue cargado en ambas tiendas.
- Confirmar en esa liberación real el recorrido completo de la nueva Action: builds, cargas, espera de procesamiento de Apple, validaciones conjuntas y envío a revisión. La imposibilidad de revertir una aceptación individual de una tienda sigue siendo una limitación externa; las barreras evitan avanzar a la etapa posterior cuando alguna plataforma falla.

## 2026-09-10 — Action unificada de release móvil

**Etapa de orquestación: completada.**

**Hecho:**
- Creado `.github/workflows/release-mobile.yml` como único punto de entrada manual para generar Android, iOS o ambas plataformas.
- `build-android.yml` y `build-ios.yml` admiten ahora `workflow_call`, pero conservan `workflow_dispatch` para poder ejecutarlos y diagnosticarlos individualmente.
- El orquestador ejecuta Android en Ubuntu e iOS en macOS como jobs paralelos y pasa a cada uno únicamente sus secretos correspondientes.
- La opción `upload_to_stores` permanece desactivada por defecto. Al activarla, Android sube como borrador interno y iOS sube a App Store Connect, todavía sin revisión ni publicación.

**Verificación:**
- Primera ejecución de `Release móvil` exitosa sobre `release2.5`, seleccionando `android-ios` y sin carga a tiendas.
- Ambos builds terminaron sin errores y generaron correctamente sus artifacts firmados.
- No se repitió la carga de `2.5.11 (67)`, ya existente en ambas tiendas; cada nuevo envío deberá usar una versión/build no utilizados.

**Siguiente etapa:**
- Diseñar y automatizar el envío a revisión y la publicación/promoción, manteniendo controles explícitos para evitar una salida accidental a producción.

## 2026-09-10 — Carga a Google Play y App Store Connect validada

**Etapa de carga a tiendas: completada.**

**Hecho:**
- Android genera el AAB firmado y, al activar `upload_to_google_play`, carga el mismo archivo en la pista interna de Google Play como borrador.
- iOS genera el IPA firmado y, al activar `upload_to_app_store_connect`, carga el mismo archivo en App Store Connect mediante una Team API Key temporal, sin enviarlo a revisión ni publicarlo.
- La versión común avanzó a `2.5.11 (67)` porque Apple ya había aprobado `2.5.10` y cerró ese pre-release train para builds nuevos; Google ya había consumido el código de prueba `66`.
- `upload-app-store-connect.sh` ya no confía sólo en el código de salida de `altool`: también analiza su salida y exige una confirmación explícita de validación y carga exitosas.

**Incidencia y corrección:**
- El primer intento de iOS fue rechazado por Apple con `Invalid Pre-Release Train` y por requerir un `CFBundleShortVersionString` superior a `2.5.10`.
- Aunque Apple imprimió `VERIFY FAILED` y `UPLOAD FAILED`, `altool` terminó con código cero y el workflow apareció exitoso. Se corrigió el script para detenerse ante esos mensajes y evitar volver a reportar un falso éxito.

**Verificación:**
- El usuario confirmó que los workflows corregidos de Android e iOS terminan correctamente y que ambas tiendas reciben la versión nueva `2.5.11 (67)`.
- Las cargas permanecen fuera de producción: Android queda como borrador interno y el build de Apple queda en App Store Connect/TestFlight, sin envío automático a revisión.

**Siguiente etapa:**
- Crear un workflow orquestador que permita iniciar Android, iOS o ambos desde una sola Action y después automatizar, con controles separados, el envío a revisión y la publicación.

## 2026-09-10 — Carga de Android a Google Play desde GitHub

**Etapa de carga Android: completada.**

**Hecho:**
- Creada una cuenta de servicio de Google, limitada a ContaBee y a pistas de prueba, y guardada en GitHub como `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.
- `build-android.yml` incluye la opción manual `upload_to_google_play`, desactivada por defecto. Al activarla conserva el AAB como artifact y luego lo carga en la pista `internal` con estado `draft`.
- Agregado `upload-google-play.sh`: autentica mediante OAuth de cuenta de servicio, crea una edición de Google Play, conserva versiones activas, se detiene si ya existe otro borrador, sube el AAB, valida la edición y sólo entonces la confirma.
- Incrementado `ApplicationVersion` de `65` a `66`; `ApplicationDisplayVersion` permanece en `2.5.10`.

**Verificación:**
- El workflow completo terminó correctamente en GitHub Actions.
- Play Console muestra el App Bundle `66 / 2.5.10`, cargado el 10-sep-2026 y en estado **Inactivo**, que corresponde al borrador esperado y confirma que no se está distribuyendo a usuarios.

**Siguiente etapa:**
- Automatizar la carga del IPA a App Store Connect sin enviarlo todavía a revisión ni publicarlo.

## 2026-09-10 — Build iOS automatizado en GitHub Actions

**Etapa iOS: completada.**

**Hecho:**
- Creado `.github/workflows/build-ios.yml`, ejecutable manualmente con `workflow_dispatch` sobre la rama seleccionada.
- El job usa `macos-26`, Xcode 26.2, el SDK/workload fijado por `global.json` y un límite de 60 minutos.
- La firma se reconstruye temporalmente desde cuatro GitHub Actions Secrets: certificado Apple Distribution, contraseña y perfiles App Store de la app y de la Share Extension.
- El workflow valida la identidad, nombres y App IDs de los perfiles antes de compilar; instala todo en un keychain temporal y elimina el material de firma al finalizar, incluso si el job falla.
- Agregados lockfiles exclusivos de iOS para `ContaBeeMovil`, `ContaBeeShareExtension` y `Contabee.Api`, junto con `ContaBeeIosOnly`, para ejecutar restore bloqueado de `ios-arm64` sin interferir con Android.
- `build-release.sh` ahora admite los valores de firma por variables de entorno, ejecuta restore bloqueado, genera el IPA firmado y valida la firma profunda y la coincidencia de versión entre la app y la extensión.
- El IPA se conserva como artifact de GitHub durante 14 días.

**Verificación:**
- Restore bloqueado de iOS exitoso para los tres proyectos; restore Android comprobado nuevamente para evitar regresiones.
- Build Release firmado local exitoso: app y Share Extension con firma válida y versión `2.5.10 (65)`.
- Primera ejecución de `Build iOS` en GitHub Actions exitosa en aproximadamente 18 minutos; el IPA firmado quedó disponible como artifact.
- Las advertencias restantes son de nulabilidad C# preexistentes en `RegistroViewModel.cs`, `AppDelegate.cs` y `ApiException.cs`; no impidieron ni invalidaron el IPA y quedan fuera del cambio de automatización.

**Siguiente etapa:**
- Automatizar el envío del AAB a Google Play y del IPA a App Store Connect, y después definir cómo se controlarán la creación de versión, revisión y publicación en cada tienda.

## 2026-09-09 — Primer build Android en GitHub Actions

**Resultado inicial:**
- El workflow reconstruyó correctamente el keystore y confirmó la misma huella SHA-256 registrada en Google Play.
- Falló en `dotnet restore --locked-mode` con `NU1004`: el restore Android de Linux se estaba comparando contra el lockfile MAUI multiplataforma.

**Corrección:**
- Agregada la propiedad de build `ContaBeeAndroidOnly` para que el script limite únicamente el proyecto MAUI a `net10.0-android`, sin alterar el framework `net10.0` de `Contabee.Api`.
- Agregado `ContaBeeMovil/packages.android.lock.json`, separado del lockfile multiplataforma que se conservará para iOS.
- `build-android-release.sh` usa esa propiedad durante restore y publish; el publish lleva `--no-restore` para no ejecutar una segunda restauración con otra configuración.

**Verificación:**
- El mismo comando de restore bloqueado que usará CI terminó correctamente para `ContaBeeMovil` y `Contabee.Api`.
- La segunda ejecución superó la separación de plataformas, pero falló porque `global.json` permitía `latestPatch`: GitHub eligió un SDK posterior cuyo `Microsoft.NET.ILLink.Tasks` implícito era `10.0.8`, mientras el SDK local `10.0.201` fijó `10.0.5` en el lockfile.
- Cambiado `rollForward` a `disable`, como requiere el uso estricto de lockfiles, y fijado `workloadVersion` en `10.0.201`. El workflow ahora imprime ambas versiones para comprobarlo.
- La tercera ejecución terminó correctamente: restauró, generó, firmó, validó y publicó el AAB como artifact. Etapa 1 Android completada.
- Actualizado `actions/upload-artifact` de `v4` a `v7` para usar Node.js 24 y eliminar la advertencia de deprecación del runner.
- Quedaron advertencias C# de nulabilidad preexistentes en `RegistroViewModel.cs` y en `ApiException.cs` generado por NSwag; no bloquean ni invalidan el AAB y su limpieza queda fuera del cambio de CI.

---

## 2026-09-08 — Preparación para automatizar builds y publicación desde GitHub

**Etapa 0: completada.**

**Hecho:**
- Seguridad: se quitó de la URL del remoto local el PAT de GitHub que estaba embebido en texto claro. El usuario confirmó que el token fue revocado; el remoto quedó como URL HTTPS sin credenciales.
- Versionado iOS: `ContaBeeShareExtension/Info.plist` ya no fija `1.0.32 (32)`. La extensión hereda `ApplicationDisplayVersion`/`ApplicationVersion` de la app mediante `AdditionalProperties`. Verificado con build Release de simulador: app y extensión generan `2.5.10 (65)`.
- Firma iOS: `build-release.sh` dejó de re-firmar manualmente el contenido del IPA (el `ContaBeeMovil_signed.ipa` existente fallaba `codesign --verify --deep --strict`). Ahora usa el IPA producido y firmado por `dotnet publish`, limpia también `bin/obj` de la Share Extension para no reutilizar su `Info.plist`, valida firma profunda de app/extensión y comprueba que ambas versiones coincidan.
- Reproducibilidad: agregado `global.json` para el SDK `10.0.201` con `latestPatch`; `Plugin.Maui.OCR` quedó fijado en `1.1.1`; generados `packages.lock.json` para los tres proyectos.
- Perfiles auditados: existen perfiles App Store de app y Share Extension, ambos con vencimiento 1-abr-2027.
- Android: localizado el keystore vigente fuera del repositorio (`../contabee-release.keystore`), alias `contabee`; nunca apareció en el historial y `*.keystore`/`*.jks` ya están ignorados. Permisos restringidos de `644` a `600`. Agregado `build-android-release.sh`: lee contraseña de forma interactiva o por variables CI, usa archivos temporales para MSBuild, fuerza formato AAB y valida firma con `jarsigner`.
- Corrección posterior: todas las rutas de `build-android-release.sh` se convierten en absolutas. MSBuild resolvía la ruta relativa del keystore desde el directorio del `.csproj` y producía `XA4310` aunque el archivo sí existía.
- Google Play: el usuario confirmó que la huella SHA-256 del certificado usado para firmar el AAB coincide con el `Upload key certificate` configurado en Play Console.

**Verificación:**
- `dotnet build ContaBeeMovil/ContaBeeMovil.csproj -f net10.0-ios -r iossimulator-arm64 -c Release -p:ArchiveOnBuild=false -p:EnableCodeSigning=false --no-restore`: exitoso, 0 errores (warnings preexistentes).
- `./build-release.sh` fuera del sandbox: exitoso. Generó `ContaBeeMovil.ipa`; firma profunda válida para app y Share Extension; ambas quedaron en `2.5.10 (65)`.
- `./build-android-release.sh`: exitoso. Generó `mx.contabee.app-Signed.aab` (54 MB), validado por `jarsigner` (`jar verified`). Certificado autofirmado RSA 2048/SHA384, vigente hasta 17-ago-2053; SHA-256 de la clave de carga: `BE:07:DF:3F:11:04:E1:9A:3F:E0:43:64:1C:8C:5D:40:EB:00:A3:4D:E6:C2:6C:6F:98:D4:D7:36:16:22:8E:10`.
- `dotnet restore ContaBeeMovil.slnx --locked-mode`: exitoso para los tres proyectos.
- `bash -n build-release.sh`, `plutil -lint ContaBeeShareExtension/Info.plist` y `git diff --check`: exitosos.

**Siguiente etapa:**
- Etapa 1 iniciada: creado `.github/workflows/build-android.yml`. Se ejecuta manualmente, instala el SDK fijado por `global.json` y el workload `maui-android`, reconstruye el keystore desde secretos, llama a `build-android-release.sh` y conserva el AAB firmado como artifact durante 14 días.
- El usuario confirmó que `ANDROID_KEYSTORE_BASE64` y `ANDROID_SIGNING_PASSWORD` ya están registrados como GitHub Actions Secrets.
- Seguridad preventiva para la siguiente parte: agregados `*.p12` y `*.mobileprovision` a `.gitignore`; no hay archivos de firma rastreados por Git.
- Pendiente: el usuario hará el commit, el merge a `main` y el push; después se debe probar la primera ejecución de Android desde Actions.
- Después de validar Android en GitHub, crear el workflow equivalente de iOS.

---

## 2026-08-17 — Aviso de horario con fotos: coach mark de la mascota (estilo tutorial)

**Idea de Beto:** con fotos ya tomadas, el aviso de fuera de horario lo da la mascota entrando desde la esquina izquierda con un globo de diálogo, cerca del botón Enviar — como el tutorial de un videojuego.

**Hecho** — nuevo control `Views/MascotaAvisoView.xaml(.cs)`, reusable:
- API: `Mensaje`, `Titulo` (bindables), `MostrarAsync(segundos = 6)`, `OcultarAsync()`, `OcultarInmediato()`.
- **Primera versión se descartó por parecer una notificación** (mascota como ícono dentro de una tarjeta + globo con pico, todo entrando junto). La diferencia con un cuadro de diálogo de juego **no está en la caja sino en el personaje**; la versión vigente:
  1. **La mascota va PARADA ENCIMA del borde superior de la caja**, medio cuerpo fuera, dibujada después de la caja en el XAML para quedar por delante del marco. Ya no hay globo ni pico: la caja *es* el diálogo, y así el texto usa el ancho completo.
  2. **Entrada en dos vectores a la vez**: la caja se desliza desde el borde izquierdo (`CubicOut`) y 130 ms después la mascota se deja caer desde arriba con `BounceOut` + `SpringOut` en escala y giro (aterriza, rebota y se endereza). Que todo entre junto es justo lo que la hacía leerse como notificación.
  3. **Bamboleo en bucle** (±6 px, 1.7 s) mientras está en pantalla: es lo que hace que el personaje se sienta vivo y no una imagen pegada.
  4. **Tecleo letra por letra** del mensaje, y al terminar parpadea el chevron de "continuar". **Tap a media frase completa el texto de golpe; tap con el texto completo cierra** — comportamiento de cuadro de diálogo de juego.
  - Marco de **2 px en `Primary`** en vez del filo hairline de las tarjetas de la app: el borde grueso de color es lo que lo lee como UI de juego.
- **`LblMedida`**: copia del mensaje completo en `Opacity=0` detrás del visible. Reserva el alto de todas las líneas desde el primer frame; sin él el tecleo iría agregando renglones y la caja daría saltos de altura a media frase. Las dos etiquetas deben mantener idénticos fuente y tamaño.
- Todo se anima con `Animation` comprometidas contra la vista (`Commit`/`AbortAnimation`) y **no** con bucles de `Task.Delay`: van sincronizadas al ticker de la plataforma y se cortan de golpe, que es lo que necesitan el bamboleo y el parpadeo (bucles infinitos). El `finished` de una `Animation` corre **también al abortarla**, y de eso depende que el `await` del tecleo siempre libere.
- El desplazamiento de entrada usa el **ancho del display**, no el de la caja: con `IsVisible=false` la vista no está medida (`Width = 0`) y quedarse corto hace que la caja "aparezca" a medio camino.
- **Halo detrás de la mascota** (`Light=#26FEC001 / Dark=#3DFFFFFF`): no es decoración — `contabeepet.png` es un dibujo de contornos negros y suelto sobre el fondo oscuro (#141414) perdería la silueta.
- ⚠ **NO lleva metadata `Inflator` en el csproj** — ver abajo, el bug de arranque que destapó.

**El coach mark quedó como ÚNICO aviso de horario.** Los otros tres se desactivaron con `IsVisible="False"` + comentario `[DESACTIVADO]` (mismo patrón que el badge del botón Enviar), sin borrar el markup:
1. **Aviso amplio** (sin fotos, mascota en grande al centro) — con él encendido el mismo mensaje se daba dos veces seguidas: mascota grande al entrar, y otra vez la del coach mark al tomar la primera foto. Al apagarlo hubo que devolver `MostrarEstadoVacio` a `!TieneCapturas`, o la zona de capturas quedaba en blanco fuera de horario.
2. **Franja de estado** (`Se procesará el lunes 9:00 a.m.`). ⚠ **Al apagarla se perdió la única forma de volver a leer el aviso**: el coach mark sale una vez por lote y se retrae solo, y era el tap en la franja lo que lo volvía a llamar. Es lo primero que hay que reactivar si eso hace falta — `OnAvisoHorarioTapped` sigue existiendo y sigue apuntando al coach mark, así que es cambiar una línea.
3. **Bloque dentro del selector "Quién captura"**. Era el más defendible de los tres: es el único momento en que el dato es **accionable**, porque ahí el usuario todavía puede mandar el lote a Mi Equipo, que no depende del horario de Contabee. Si alguno merece volver, es éste.

**En `PaginaCaptura`:**
- El coach mark se monta en el Grid raíz con `Margin="10,0,10,56"` (apoyado sobre la fila de botones sin comerse su área de toque), **después** del contenido y **antes** del scrim, para que el flyout "Quién captura" lo tape.
- Disparo enganchado a `NotificarPanelCentral()` — ahí desembocan todos los caminos que agregan fotos (cámara, imagen compartida y fotos guardadas pasan por `OnCapturasCollectionChanged`), más el cambio de crédito y el timer del minuto. La bandera `_coachMarkHorarioMostrado` es la que garantiza **una vez por lote**; se rearma al quedar el lote en 0 (envío exitoso o borrar todas).
- Delay de 450 ms antes de animar: con fotos guardadas el disparo cae dentro de `OnAppearing` y sin la pausa la entrada se ve a tirones. `OnDisappearing` llama `OcultarInmediato()` para no dejar animaciones corriendo sobre una página que ya se fue.
- Tocar la **franja de estado** ahora vuelve a llamar a la mascota en vez de abrir el popup centrado.

**Redacción nueva (dada por negocio):** título **"Sigue enviando tus fotos"** + mensaje *"Estamos fuera de horario hábil pero las procesaremos a la brevedad {hoy | mañana | el próximo lunes} a primera hora, o antes si es posible."*
- El título se aplicó a **las tres vistas** que muestran `Mensaje` (aviso amplio, coach mark y tarjeta del selector "Quién captura") porque el **"las" de "las procesaremos" toma de ahí su antecedente**. Sustituye al viejo "Fuera de horario" del selector y al "Haremos lo posible por tenerlas antes…" del aviso amplio, que ahora sería redundante. Si se cambia el título, revisar que el pronombre siga teniendo a qué referirse.
- **La regla se enunció como "menos de 24 h → mañana; más de 24 h → día de la semana", pero se implementó por día de calendario.** Coinciden en todos los casos menos uno, y ahí la de 24 h se equivoca: a las **7:00 de un martes** la reanudación es ese mismo martes a las 9:00 — faltan 2 horas ("menos de 24") pero decir "mañana" sería falso. Por eso existe la rama **"hoy"**, que la regla original no contempla porque sólo pensaba en el caso de después de las 18:00.
- Se agregó coma antes de "o antes si es posible" y punto final; el resto es literal.
- `MensajeBreve` (la franja: *"Se procesará el lunes 9:00 a.m."*) y `ResumenCorto` (*"reanuda lun 9:00"*) **no se tocaron**: son huecos de una línea y ahí sí se espera la hora exacta. La redacción nueva dice "a primera hora" a propósito — el compromiso es de prontitud, no de reloj.

**Decisiones tomadas (con Beto):**
- **No bloquea, sin velo.** Se descartó el modal con scrim de la imagen de referencia: interrumpe justo cuando el usuario iba a enviar y contradice la decisión vigente de que el horario sólo informa.
- **Se retrae sola a los 6 s** contados **desde que termina de teclear** (no desde que aparece), dejando la franja de estado como rastro permanente — tocarla la vuelve a llamar. Se descartó que se quedara hasta cerrarla porque tapa la esquina del carrusel mientras el usuario decide.
- **Una vez por lote**, no por foto: a la tercera foto la animación estorbaría a quien captura varios tickets seguidos.

**Bug de arranque destapado de paso: `Inflator` en el csproj tronaba la app, y la nota de julio tenía el diagnóstico al revés.**
- Síntoma: `XamlParseException: No embeddedresource found for __XamlGeneratedCode__.__Type21484A13DD1B76E5` al correr. El tipo NO era ninguno de los archivos nuevos: era **`Resources/Styles/AppStyles.xaml`**, que `App.xaml` carga al arrancar.
- Causa real: con `MauiXamlInflator=SourceGen` **el .xaml no se embebe como recurso** (verificado sobre el binario: 0 ocurrencias de XML de XAML dentro de `ContaBeeMovil.dll`; los `ContaBee.*.xaml` que sí aparecen son argumentos del atributo `XamlResourceId`, no recursos). SourceGen emite para cada XAML un stub `.sg.cs` cuyo `InitializeComponent` llama `LoadFromXaml`, y aparte el `.xsg.cs` con la implementación real que lo reemplaza. **Poner `Inflator` impide que se genere el `.xsg.cs`**, así que el archivo se queda con el stub, llama `LoadFromXaml` y busca el recurso inexistente. `Inflator="Runtime"` falla siempre; `Inflator="Default"` falla en Debug (Default = Runtime en Debug, XamlC en Release) — por eso `ActualizacionPopup` "pasó" las pruebas de julio, que fueron en Release.
- Se eliminaron **los dos** overrides del csproj (`AppStyles.xaml` y `ActualizacionPopup.xaml`) y quedó un comentario grande prohibiéndolos. Comprobado con `-p:EmitCompilerGeneratedFiles=true`: antes 74 `.xsg.cs` y esos dos archivos sin el suyo; después 76, y **ningún** XAML del proyecto se queda sin implementación compilada.
- **Costo:** se pierde XAML Hot Reload sobre esos dos archivos. Es lo que se estaba comprando a cambio de que la app no arrancara.
- Cómo diagnosticar si vuelve a pasar: `dotnet build -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath=<dir>` y buscar el hash del error en `<dir>` — el archivo que lo declara es el culpable.

**Se evaluó una segunda opción y se descartó.** `MascotaAvisoComicView` (mascota a la **derecha**, globo con pico y título en mayúsculas, sin tarjeta detrás) convivió con la actual detrás de un conmutador de Modo Dev. **Beto eligió la de la izquierda**; el control, la interfaz `IAvisoMascota` y el conmutador se eliminaron. Recuperable del historial de git si se quiere retomar.

**Ajustes finales pedidos por Beto sobre la opción ganadora:**
- Se probó **la caja arriba y la mascota abajo** para que el texto no se disputara la franja inferior con el selector "Quién captura", y **se revirtió**: quedó la disposición original —mascota parada sobre el borde superior de la caja— y el conflicto con el selector se resolvió por el otro lado (ver abajo: el aviso sube por encima de la tarjeta).
- **Efecto de capas**: la mascota se lee como un plano por delante de la caja. Lo que lo consigue es que su **disco de fondo pasó de velo translúcido a opaco (`CardBackground`) con filo hairline y sombra propia** — sin algo opaco que proyecte sombra, mascota y caja se ven como un solo plano. Y el solape subió de 28 a 40 px (`Margin` superior de la caja 72 → 60).
  - ⚠ La sombra va en ese `Border` y **no en el `Image`**: en Android la sombra de una imagen con transparencia sigue el rectángulo del control, no la silueta del dibujo — saldría un cuadro oscuro detrás de la mascota.
  - El disco opaco además sustituye al halo como solución del contraste en tema oscuro (los contornos negros de `contabeepet.png` sobre #141414).
- **Botón de cerrar (✕) en su propia fila, abajo a la derecha**, no junto al título. Ahí arriba compite con el hueco de 96 px de la mascota y con el reloj, y en pantallas de 360 dp no quedaba ancho para que el título entrara en una sola línea.
- **Se quitó el tecleo letra por letra.** El mensaje aparece completo. Eso volvió innecesario el truco de `LblMedida` (la copia en opacidad 0 que reservaba el alto para que la caja no saltara de tamaño a media frase) y también el chevron de "continuar" con su parpadeo: se eliminaron los tres.
- **Ya no se retrae solo** — se queda hasta que lo cierren. Se fue toda la maquinaria de auto-ocultado (`CancellationTokenSource`, `segundosVisible`). Tocar la caja también cierra, como antes.
- Lo único que quedó del "está vivo" es el **bamboleo en bucle**, que ahora corre indefinidamente mientras el aviso esté en pantalla.

**Se está probando una tercera forma: `MascotaVinetaView` (la activa hoy).** Tira de cómic **vertical pegada al borde izquierdo**, globos de diálogo arriba y la mascota al pie; entra deslizándose desde la izquierda y los globos brotan **uno tras otro** (simultáneos parecerían dos bloques de texto sueltos). `MascotaAvisoView` se conserva sin borrar: **las dos exponen la misma API**, así que volver es cambiar el tipo en el XAML de `PaginaCaptura`, sin tocar el code-behind.
- **Media pantalla exacta, sin cuentas:** la raíz es un `Grid` de dos columnas iguales del que sólo se usa la primera. Nada de `WidthRequest` calculado.
- **Sin marco ni fondo**: el contenedor es transparente, sólo se ven la mascota (grande, a todo el ancho de la media pantalla) y los globos. Nació con marco grueso de viñeta y **Beto pidió quitarlo**. Dos consecuencias: (1) el contraste pasó a cada globo, que llevan **sombra propia** — en tema claro el blanco del globo y el #fefdfc del fondo son casi el mismo color; (2) la mascota se quedó **sin respaldo**, así que en tema oscuro sus contornos negros pierden nitidez contra el #141414. Es el precio aceptado de quitar la card.
- Sin fondo, el contenedor ya no captura toques de forma fiable: **el tap para cerrar vive en cada globo**, que sí tienen relleno.
- **El margen superior lo pone la página** (`ActualizarMargenAviso`), no el XAML: sale de `ZonaCapturas.Y` — donde terminan los formularios, que cambia al desplegar "Más opciones". Se llama en `OnZonaCapturasSizeChanged` **fuera del guard de "el alto no cambió"**, porque la posición de la zona de fotos se mueve aunque el alto acabe igual.
- **Al abrir el selector, es el SELECTOR el que se repliega a la mitad derecha** (`ActualizarMargenFlyout`), no la tira la que se encoge — ocupa justo el hueco que ella deja. Sin la tira en pantalla recupera su ancho completo. ⚠ A media pantalla las dos tarjetas de crédito ("Mi Equipo" / "Contabee") quedan estrechas; si el texto se corta, toca apilarlas en vertical.
- Globos sin trazo y picos `Polygon` del mismo relleno: con borde propio habría que tapar la línea del globo en la base del pico y esa costura siempre se ve.

**Dos consecuencias de que el aviso ya no se cierre solo, y cómo se resolvieron:**
- **Abrir una foto lo mataba para siempre.** El visor de imagen navega → `OnDisappearing` → `OcultarInmediato()`, y al volver la bandera de "una vez por lote" impedía que el disparo normal lo repitiera. Ahora `OnDisappearing` guarda `_avisoHorarioPendienteReanudar = AvisoMascotaHorario.IsVisible` y `OnAppearing` lo vuelve a sacar. La distinción clave: **si el usuario lo cerró, `IsVisible` ya era false**, así que cerrar sigue siendo definitivo. Al reanudar se revalida `MostrarAvisoHorario && TieneCapturas` por si entró el horario hábil mientras estuvo fuera.
- **Se disputaba la franja inferior con el selector "Quién captura".** En vez de ocultarlo —el usuario necesita leerlo justo cuando decide quién captura— **el aviso sube por encima de la tarjeta al abrirla y baja al cerrarla** (`SubirAvisoSobreFlyoutAsync`). Además se movió en el XAML a **después** del selector, para que el scrim no lo atenúe y siga legible.
  - El desplazamiento se calcula con `FlyoutCredito.Height` + los márgenes, que están **replicados como constantes en el code-behind** (`MargenInferiorFlyout=74`, `MargenInferiorAviso=56`): si cambian en el XAML hay que actualizarlos ahí.
  - Lleva un `Task.Delay(16)` antes de medir: en la **primera** apertura la tarjeta aún no está medida y `Height` devuelve 0, lo que dejaría el aviso encimado en vez de arriba. Hay un valor de respaldo (170) por si aun así llega en 0.

**Pendiente:**
- Probar en dispositivo (Android/iOS). Compiló verde en `net10.0-android` (`-t:Compile`, 0 errores).
- **Sin verificar:** en un build incremental aparecieron 4 XAML preexistentes sin `.xsg.cs` (`DetalleComprobacionPage`, `PaginaComprobaciones`, `DetalleDevolucionPage`, `RestablecerContrasenaPage`). El compile completo anterior daba 0, así que lo más probable es que sea artefacto de `EmitCompilerGeneratedFiles` en incremental — y esas páginas funcionan en producción, cosa imposible si de verdad cayeran a `LoadFromXaml`. **No se pudo confirmar con un `-t:Rebuild`: el `obj\` estaba bloqueado por el IDE.** Vale la pena rehacer la medición tras un Rebuild limpio.
- El csproj tiene **7 entradas `MauiXaml Update` duplicadas** (`FiltrosDevolucionesView`, `CrearDevolucionPopup`, `ActualizarDevolucionPopup`, `ActualizarComprobacionPopup`, `DetalleDevolucionPage`, `PaginaComprobaciones`, `DetalleComprobacionPage`). No parecen causar daño —todas tienen su `.xsg.cs`— pero son ruido y conviene limpiarlas.
- **`Views/HorarioCapturaPopup.xaml` quedó sin usar** — era el único destino del tap en la franja. Se conserva por si el coach mark no convence en dispositivo; si convence, se puede borrar.

---

## 2026-08-06 — Permiso de cámara: re-pedir en cada intento + salida a Ajustes

**Bug:** si el usuario negaba el permiso de cámara (aunque fuera por error), la función quedaba muerta: `TomarFotoAsync`/`EscanearQrAsync` llamaban `Permissions.RequestAsync` y con `!= Granted` devolvían `string.Empty` **sin decir nada**. Tras la 2ª negación (Android) o la 1ª (iOS) el SO ya no muestra su diálogo, así que el botón dejaba de responder para siempre.

**Hecho** — nuevo `Services/Permisos/IServicioPermisos` + `ServicioPermisos` (singleton en `MauiProgram`), único punto para pedir permisos:
- `CheckStatusAsync` → si ya está concedido, ni molesta. Si no, **re-pide en cada intento** (la negación no se cachea nunca).
- Distingue negación temporal de permanente con **`Permissions.ShouldShowRationale<T>()`**: `true` → el SO sí volverá a preguntar, se ofrece "Permitir" y se re-pide en un loop; `false` → negación permanente (Android "no volver a preguntar" / iOS cualquier negación) → alerta con **"Abrir ajustes"** (`AppInfo.Current.ShowSettingsUI()`), que es el único camino real.
- Todo lo de `Permissions` va por `MainThread.InvokeOnMainThreadAsync` con cast explícito (`(Func<Task<PermissionStatus>>)`) — sin el cast la sobrecarga `Func<T>` vs `Func<Task<T>>` queda ambigua y no compila.
- `ServicioCamara` (foto y QR) y `QRPage.OnAppearing` ya solo llaman al servicio. `QRPage` **cierra el modal** si no hay permiso (antes dejaba visor negro con un alert sin salida) y al volver de Ajustes su `OnAppearing` re-evalúa → el escáner queda operativo sin reiniciar la app.

**Pendiente:** probar en dispositivo el ciclo completo (negar 1 vez → volver a tocar → aparece diálogo; negar 2 veces → "Abrir ajustes" → activar → tocar de nuevo funciona), en Android e iOS. Compiló verde (`-t:Compile`, net10.0-android). El permiso de **notificaciones iOS** (`SharedImageHandler`) sigue pidiéndose solo si `NotDetermined` y no ofrece Ajustes — quedó fuera de alcance.

---

## 2026-08-06 — Propiedades de usuario (Equipo): modelo de "aplicar al instante"

**Regla de trabajo (vale para todas las sesiones, también en CLAUDE.md):** **Beto compila y corre la app.** Claude entrega el código y dice qué probar; compilar solo para cazar errores de compilación, nunca dar por verificado en dispositivo.

**Hecho** (`Views/PropiedadesUsuarioPopup.*`, `Pages/Equipo/EquipoViewModel.cs`):
- El switch de **Usuario activo** salió del encabezado y bajó a la lista de Propiedades, junto a *Puede Capturar*, con el mismo estilo.
- **Se eliminó el botón Guardar.** Antes convivían dos modelos de guardado en el mismo formulario (activo = instantáneo, captura = diferido) sin nada que lo señalara; juntos en la misma lista eso era indistinguible. Ahora **ambos switches guardan al vuelo**, con indicador en su propia fila (el formulario ya no se oculta ni salta) y reversión + toast si el backend falla. Único botón: **Cerrar**.
- Efecto secundario resuelto: ya no se pueden perder cambios pendientes al desactivar al usuario (antes *Guardar* se deshabilitaba y el cambio de captura quedaba huérfano).
- **Desactivar pide confirmación** (`IServicioAlerta`) por ser destructivo; activar no. Etiqueta de ayuda cuando la fila de captura está bloqueada — antes solo se atenuaba sin explicación.
- **Vocabulario: "colaborador", no "usuario" ni "vínculo".** `SetActivaAsociacion` desactiva **solo la pertenencia a esta cuenta fiscal**; la cuenta de ContaBee del otro usuario sigue funcionando normal. Textos: "Colaborador activo" / "Desactivar colaborador" / "Colaborador desactivado". **No** redactar como si se le desactivara la cuenta al usuario ("vínculo" y "miembro" se probaron y se descartaron). La confirmación se dejó corta a propósito (`¿Desea desactivar a {nombre}?`). ⚠ Ojo: "colaborador" aquí NO se refiere al **crédito de Colaboración** (comprobaciones/devoluciones) — son cosas distintas con nombre parecido.

**Etiqueta de tipo en las tarjetas de Equipo** (`EquipoUsuarioItem.TipoCuentaTexto` + `TemplatePropio`): ahora describe el rol en el equipo, no el tipo de cuenta. Solo 3 casos: `LoginLessCliente` → "Colaborador Login Less", `UsuarioCaptura` → "Captura", resto → "Colaborador". En la tarjeta del **usuario en sesión se quitó la etiqueta** (el badge "Yo" ya lo identifica). Se perdieron a propósito "Propietario", "Empleado" y "Empleado / Cliente".
- ⚠ El valor inicial de *Puede Capturar* se asigna con `_suprimirEventos = true`: sin eso, abrir el popup dispararía un guardado.

**Ocultar capturistas de la lista: se hará en el BACKEND, no en la app.** Se probó un `.Where(u => u.TipoCuenta != UsuarioCaptura)` en `MapearItems` y **se revirtió**: el `Total` lo manda el servidor, así que filtrar del lado del cliente descuadra el contador ("N encontrados" ≠ tarjetas visibles) y deja páginas cortas o vacías. La búsqueda de identidad tampoco expone `TipoCuenta` como propiedad filtrable (acepta `NombreEmail`, `AsociacionActiva`, `PuedeCapturar`). Beto lo excluye desde el endpoint → la UI no cambia.

**Pendiente:** probar en dispositivo el **`AlertaPopup` sobre el popup abierto** (popup anidado — no hay precedente en el proyecto; los demás alerts salen desde una página). Si en Android queda detrás o cierra el popup de propiedades, cambiar a una fila de confirmación en línea dentro de la misma tarjeta.

---

## 2026-08-05 — Horario de captura de ContaBee (aviso en PaginaCaptura)

**Regla:** ContaBee captura Lun-Vie 9:00-18:00 **hora central de México**, salvo feriado. En los **últimos 3 días del mes** el horario aplica siempre (9-18), aunque caiga en sábado, domingo o feriado — es el cierre mensual.

**Hecho:**
- `Services/Horario/` nuevo: `IServicioHorarioCaptura` + `ServicioHorarioCaptura` (regla, cálculo del siguiente día hábil y redacción del mensaje) e `IProveedorFeriados` + `ProveedorFeriadosVacio`. Registrados en `MauiProgram`.
- `PaginaCaptura`, el aviso vive en **tres lugares y ninguno ocupa espacio permanente**:
  1. **Sin fotos** (`MostrarAvisoHorarioAmplio`): ocupa la zona central con la mascota `contabeepet.png` a todo el alto sobrante + píldora "Fuera de horario de captura" + el mensaje. Sustituye al estado vacío "Sin Capturas" (`MostrarEstadoVacio`) — es el mismo hueco.
  2. **Badge de reloj montado en la esquina del botón Enviar** (`MostrarAvisoHorario`); tap → `Views/HorarioCapturaPopup` con la mascota y el mensaje completo. Va medio fuera del botón (`TranslationX=4, Y=-8`) para que su área de toque no se coma la de Enviar, y con fondo `OnPrimary` porque el botón ya es amarillo. Estuvo en el `TitleView` un rato, pero ahí quedaba pegado al badge de créditos y con `SoloCaptura` se veían dos píldoras amarillas iguales.
  3. **Flyout "Quién captura"**: bajo los créditos de Contabee sale `ResumenHorario` ("reanuda lun 9:00"), que es el momento en que el usuario decide. Usa `FueraDeHorario` (sin mirar el crédito activo), no `MostrarAvisoHorario`.
- Texto: *"Las actividades de captura de Contabee reiniciarán {…} y haremos nuestro mejor esfuerzo por tenerlas listas a la brevedad."*
- Las visibilidades se recalculan juntas en `NotificarPanelCentral()`, que hay que llamar donde cambie `TieneCapturas` o el crédito activo — si no, el aviso y el estado vacío se pisan.

**Reorganización de `PaginaCaptura` (mismo cambio):** la pantalla ya venía apretada y en celulares chicos el área de fotos quedaba inservible. Ahora Medio Pago, Tarjeta y **Uso Factura (ancho completo)** quedan siempre visibles; Sólo evidencia, Urgente, Desglosar IEPS y Notas se fueron a un desplegable **"Más opciones"** (`OpcionesAvanzadasVisibles`, colapsado por default, se recuerda en `Preferences`). Cuando está colapsado, `ResumenOpcionesAvanzadas` lista en la cabecera lo que quedó activo ("Evidencia · IEPS") — **no quitar**: son opciones que cambian el CFDI y no deben esconderse.
- El texto adapta el "cuándo": `hoy a las 9:00 a.m.` / `mañana a las…` / `el próximo lunes…` (+ día y mes si cae a más de 6 días).
- Se reevalúa cada minuto con un `IDispatcherTimer` mientras la página está visible (arranca en `OnAppearing`, para en `OnDisappearing`), para que el aviso aparezca/desaparezca al cruzar las 9:00 / 18:00 sin salir de la pantalla.
- Se renombró `Resources/Images/ContabeePet.png` → `contabeepet.png`: Resizetizer exige nombres en minúsculas y **rompía el build de Android**.

**Decisiones tomadas (con Beto):**
- **Solo informa, no bloquea.** Fuera de horario el usuario puede seguir tomando fotos y enviando; el lote entra a la cola. Bloquear el envío arriesgaba tirar el trabajo de capturar.
- **Solo aplica al crédito de Captura** (`UsarCaptura`). En Autoservicio captura el propio usuario, así que el horario de ContaBee no lo afecta y el banner no aparece.
- **Sin feriados por ahora.** `ProveedorFeriadosVacio` devuelve siempre false; la lógica de feriados ya está escrita y probada en `ServicioHorarioCaptura`, solo falta la fuente de datos.
- Hora central resuelta por `TimeZoneInfo` (`America/Mexico_City` → `Central Standard Time (Mexico)` → UTC-6 fijo como último recurso). **No** se usa la hora del dispositivo: puede estar mal configurada o el usuario de viaje.

**Pendiente:**
- **Enchufar el endpoint de feriados** (ya existe en una rama pendiente del backend): implementar `IProveedorFeriados` contra el cliente NSwag y cambiar el registro en `MauiProgram` — no toca ni el servicio ni la página.
- Verificar el aviso en dispositivo. Para forzarlo: activa **Modo Desarrollador** (10 taps a la versión en Acerca de) y toca el título "Captura" — cada tap recorre los modos de `SimulacionesHorario` (hora real / sábado 11:00 / hoy 21:00 / hoy 07:00 / último día del mes) y escribe `ServicioHorarioCaptura.MomentoSimuladoCentral`. Se guarda en `Preferences`. **No** está tras `#if DEBUG` a propósito: las pruebas son en celular con builds normales, donde ese símbolo no existe; el gate real es `AppState.EsDev`.
- `PuedeSerUrgente` sigue usando `DateTime.Now.Hour < 20` (hora **del dispositivo**, no central). Quedó fuera de alcance, pero es la misma clase de bug que este cambio evita.
- **Nada de esta sesión pasó por el compilador**: el `obj\` de Android estuvo bloqueado por el IDE (`banditoth.MAUI.DeviceId.dll` en uso) toda la sesión. Solo se validó que los XAML parsean como XML bien formado. El único error de compilación que sí salió y se corrigió: `ShowPopupAsync` vive en `CommunityToolkit.Maui.Extensions`, no en `.Views`.
- **Las preferencias `captura_*` son por dispositivo, no por usuario.** `Preferences` es de la instalación y **nadie llama a `LimpiarPreferencias()`** en el logout (existe en `ServicioAlmacenamiento` sin un solo llamador). Si otro usuario entra en el mismo celular hereda tarjeta, notas, forma de pago y las banderas de CFDI del anterior — no solo el estado del desplegable. Preexistente, no lo introdujo este cambio. Arreglo propuesto y **no** implementado (Beto lo dejó pasar por ahora): prefijar las claves con el id de usuario (`captura_tarjeta_id__{userId}`), preferible a limpiar todo en el logout porque eso también borraría modo dev, versión ignorada y caché del dashboard.

---

## 2026-08-04 — "Buscar actualizaciones" manual en Acerca de

**Hecho:**
- `IServicioActualizacion.VerificarManualAsync()` (nuevo) + enum `ResultadoChequeoManual` (`HayActualizacion` / `Actualizado` / `SinConexion` / `NoDisponible`). El núcleo común quedó en `ConsultarYAvisarAsync(respetarIgnorada)`, que ahora comparte con `VerificarAsync`; se llama con el `SemaphoreSlim` ya tomado.
- Diferencias del chequeo manual vs. el automático: **no** aplica el throttle diario ni respeta `Actualizacion_VersionIgnorada` (si el usuario lo pide, se consulta y se avisa siempre), y **devuelve** resultado para poder responder también cuando NO hay actualización. Sí sigue registrando `Actualizacion_UltimoChequeo` y sí sigue guardando el "Ahora no".
- `AcercaDePage`: tarjeta nueva "Buscar actualizaciones" (`arrow_sync_20_filled`) justo bajo la de versión, con loader de puntos reusando el patrón de Servicios/Carga actual y guard `_verificandoActualizacion` contra doble tap. Con actualización disponible el aviso lo muestra el servicio; el toast de la página solo cubre los casos sin popup (al día / sin conexión / no disponible).

**Decisiones tomadas:**
- Si ya hay un chequeo en curso (o un aviso en pantalla) el manual sale con `NoDisponible` en lugar de esperar — el `_gate` se toma con `WaitAsync(0)`, igual que el automático, para no apilar popups.
- En Windows/MacCatalyst el chequeo devuelve `NoDisponible` (el backend solo conoce Android e Ios). No se ocultó el botón por plataforma.

**Pendiente:** probar en dispositivo (Android/iOS): al día, con versión nueva, y en modo avión.

---

## 2026-07-31 — Aviso de actualización adaptado al contrato final del backend + botón de prueba

**Contexto:** el backend ya deployó el control de versión, pero con un contrato **distinto** al que la app asumía. `GET /app/version-movil` (identity, `[AllowAnonymous]`) ya **no** devuelve `versionMinima` / `versionRecomendada`, solo `versionActual` + urls. La comparación ahora la hace el servidor en un endpoint nuevo. Con el contrato viejo el aviso **nunca se hubiera mostrado** (ambas versiones llegaban null → salía por el `return`).

**Hecho** (`Services/ServicioActualizacion.cs`, `AppShell.xaml` + `.xaml.cs`):
- **Nuevo endpoint:** `GET /api/identity/app/version-movil/verifica?version={mayor.menor.parche}&plataforma={Android|Ios}`. Se manda `AppInfo.Current.Version` recortada a 3 componentes (AppInfo puede traer 4). Respuesta: `requiereActualizacion` (único campo que decide), `urlActualizacion`, `versionActual`, `mensaje`.
- **400 = no actualizar, seguir de largo.** Pasa naturalmente en builds internos/TestFlight adelantados a lo publicado, y en versión no parseable. Se loguea y se trata como "no hay update"; **no** cae al fallback de tienda.
- **Se eliminó el concepto de versión obligatoria** (`_obligatoriaPendiente`, `VersionMinima`, popup sin botón cancelar): el backend ya no lo expone, el aviso es informativo y no bloqueante. Si más adelante reintroducen "versión mínima", hay que volver a agregarlo.
- **Plataformas no contempladas** (Windows / MacCatalyst): se omite el chequeo, el backend solo conoce `Android` e `Ios`.
- Fallback a tienda (iTunes lookup / scrape de Play) **se conserva** pero solo para cuando el backend no responde (red caída, 5xx); ahora hace la comparación local y produce el mismo `ResultadoVersion`.
- DTO local renombrado a `RespuestaVerificacion` y **anidado privado** dentro del servicio: NSwag ya genera `VerificacionVersionMovilRespuesta` y `VersionMovilRespuesta` en `Contabee.Api.Identidad` y chocaban por nombre.
- Throttle diario, ignore con caducidad de 3 días y guard `SemaphoreSlim` se mantienen igual; la clave `Actualizacion_VersionIgnorada` ahora guarda `versionActual` del servidor.
- Hubo un botón dev en el menú lateral para forzar el aviso; se **eliminó** una vez validada la apariencia en dispositivo (junto con `MostrarAvisoDemoAsync`). Recuperable del historial si se vuelve a necesitar.

**Apariencia — popup dedicado `Views/ActualizacionPopup.xaml`:** el aviso ya no usa `AlertaPopup`. Decisión deliberada: `AlertaPopup` es el alert genérico de toda la app (cerrar sesión, confirmaciones, errores) y no debe cargar con la identidad visual de esta pantalla. Diseño "hero de marca" elegido por Beto: banda superior `Primary #fec001` de 118px con dos elipses blancas decorativas (opacidad 0.16/0.12) y el ícono `arrow_download_24_filled` en círculo blanco de 72px; cuerpo con `Title3` + `Body2`; píldora `Alternate` con **instalada → nueva** (`1.0.38 → 2.5.6`); `PrimaryButton` a ancho completo y **"Ahora no" como texto plano** (no botón) para que la acción secundaria no compita.
- La píldora se **oculta** si falta alguna de las dos versiones (fallback a tienda / backend sin configurar).
- **Tocar fuera ≠ "Ahora no":** el popup expone `Confirmado` y `Pospuesto`; solo el "Ahora no" explícito persiste `Actualizacion_VersionIgnorada` (3 días). Cerrar tocando afuera no silencia nada — el throttle diario ya evita que insista ese día.
- En el aviso de muestra (botón dev), si `versionActual` del backend coincide con la instalada se enseña la instalada +1 en el parche, para que la píldora no se vea `1.0.38 → 1.0.38`.
- `ServicioActualizacion` ya **no** depende de `IServicioAlerta`; monta el popup directo con el guard de `PaginaSinConexion` que tenía `ServicioAlerta`.

**Trampa de `MauiXamlInflator=SourceGen` (csproj:28) — leer antes de agregar XAML nuevo.** Al correr el popup por primera vez reventó con `XamlParseException: No embeddedresource found for __XamlGeneratedCode__.__Type<hash>`. Se aplicó `<MauiXaml Update="Views\ActualizacionPopup.xaml" Inflator="Default" />` copiando el precedente de `AppStyles.xaml` (`Inflator="Runtime"`).

> ⛔ **CORRECCIÓN (2026-08-17): ese diagnóstico estaba al revés y el "arreglo" era la CAUSA.** Ver la entrada del 2026-08-17; ambos overrides se eliminaron del csproj. El síntoma que se anotó aquí como evidencia a favor —"con `Inflator="Default"` deja de generarse el `.xsg.cs` del archivo"— es exactamente el defecto: sin `.xsg.cs` el archivo se queda sólo con el stub `.sg.cs`, que llama `LoadFromXaml` y busca un recurso que bajo SourceGen no existe.

**Estado:** probado en dispositivo por Beto — aprobado. Pendiente menor: revisar en tema claro/oscuro que el hero amarillo se recorte bien en las esquinas redondeadas (el clipping del `Border` puede variar por plataforma).

---

## 2026-07-17 — Material Symbols como fuente propia + eliminación de MauiIcons (NuGet)

**Contexto:** el jefe pidió 3 íconos de Material (`receipt`, `price_check`, `payment_arrow_down`) para las tabs de Facturación/Comprobaciones/Devoluciones; MauiIcons (NuGet) tenía historial de fallas ("tofu") y ya casi no se usaba.

**Hecho:**
- **Material Symbols integrado igual que FluentUI:** `Resources/Fonts/MaterialSymbols-Regular.ttf` (FILL=0) y `MaterialSymbols-Filled.ttf` (FILL=1), generados como instancias estáticas (~1.4 MB c/u) desde la fuente variable oficial (10.6 MB) con `fontTools.varLib.instancer` (wght=400, GRAD=0, opsz=24). Nombre interno de cada ttf renombrado ("Material Symbols" / "Material Symbols Filled") para que iOS no las pise entre sí. Clases `MaterialSymbols.cs` / `MaterialSymbolsFilled.cs` (4,266 constantes c/u, generadas del `.codepoints` oficial; dígito inicial → prefijo `_`, keywords C# → `@`). Registradas en `MauiProgram.cs`.
- **Alcance final: MaterialSymbols SOLO en los 3 tabs pedidos.** Facturación → `receipt`, Devoluciones → `payment_arrow_down`, Comprobaciones → `price_check` (variante filled), en `SimpleTabBar` (el activo) y también en `CurvedTabBar` (control huérfano, ninguna página lo usa — se migró por consistencia, no se eliminó por si se retoma). Inicio y Equipo siguen en FluentUIFilled.
- **MauiIcons eliminado por completo** (3 PackageReference + entradas en `MtouchInterpreter`, `UseMaterialMauiIcons()`, 42 `xmlns:mi` huérfanos, ~15 `using MauiIcons.*`). Los 2 usos reales que tenía MauiIcons (botones de cámara de `PaginaCaptura`, palomita de `SelectorFlotante`) se migraron a **FluentUIFilled** (`camera_20_filled` / `checkmark_20_filled`), no a MaterialSymbols — Beto pidió mantener MaterialSymbols acotado solo a los 3 tabs mientras se evalúa. Converters `TipoProcesoCapturaIconConverter` y `ClaveFormaPagoIconConverter` **eliminados** (estaban declarados como resources en `LoteCapturaCardView` pero ningún binding los usaba). Warm-up de fuentes en `App.xaml.cs` actualizado (incluye "MaterialSymbols"/"MaterialSymbolsFilled" junto a las FluentUI).
- Regenerar/subsetear: el proceso quedó en `build_material.py` (scratchpad de la sesión, no en repo); la fuente origen es github.com/google/material-design-icons `variablefont/`.

**Decisiones tomadas:**
- Se embarca el set completo (~2.8 MB total) y no un subset, a petición de Beto: si tras probar le gusta, planea migrar TODOS los íconos de la app a Material Symbols.
- Hallazgo: el "tofu" histórico de MauiIcons NO era falta de registro (`UseMaterialMauiIcons()` sí existía); causa nunca confirmada.

**Pendiente / próximos pasos:**
- Beto compila y prueba en dispositivo (el primer build con MaterialSymbols compiló verde; tras quitar MauiIcons el build local falló solo por lock de `obj\` del IDE, no por código).
- Posible migración total FluentUI → Material Symbols si convence.

---

## 2026-07-15 — Fix Tienda/IAP: rename `pasarelarPago` → `pasarelaPago` del backend

**Causa:** commit `81bf5e9` del backend ("Ajustes gestion de carritos en portal", PR #81) renombró en `DtoCreaCarritoCompras` (clase base del `DtoComprobanteCompra` que reciben `/iappurchases/verificar` y `/iappurchases/completar`) la propiedad `PasarelarPago` → `required PasarelaPago`. Doble ruptura: cambia el nombre JSON **y** al ser `required` en System.Text.Json un body sin `pasarelaPago` falla la deserialización → 400 → la app lo lee como "compra no válida".

**Hecho:**
- Swagger ya venía actualizado en el working tree; el cliente NSwag **se genera en build** (`OpenApiReference` → `obj/ServicioEcommerceClient.cs`, no se commitea), así que "regenerar" = compilar. Solo faltaba adecuar los call sites hechos a mano.
- Renombrado `PasarelarPago` → `PasarelaPago` (enum + propiedad) en `Contabee.Api/ServicioEcommerce.cs` y `Pages/Tienda/TiendaPage.xaml.cs` (ambos bloques: `EnviarAlBackendYCompletarAsync` y `ProcesarCompraDirectaAsync`, en las 3 ramas `#if IOS/ANDROID/#else`). Cero referencias viejas restantes.
- Verificado el contrato de salida en el cliente generado: `[JsonProperty("pasarelaPago", Required = Always)]` + `StringEnumConverter` → manda `"pasarelaPago":"Apple"|"Google"`, que es lo que el back espera.
- Build OK en `Contabee.Api`, `net10.0-android` y `net10.0-ios`.

**Segundo bug (silencioso, de dinero) — precios por pasarela.** Al auditar los 4 swagger se encontró que `DtoPrecioProducto` ganó la propiedad `pasarela`: el catálogo ya **NO** devuelve un precio Público por producto sino **cuatro**, uno por pasarela y con importes distintos (`CAPTURA15`: Interbancario $80 / MercadoPago $90 / Apple $90 / Google $90). La app hacía `Precios.First(pr => pr.Tipo == Publico)`, que como Interbancario va primero en el arreglo **siempre tomaba el precio Interbancario** → el `MontoCompra` que se persiste quedaba por debajo de lo que realmente cobró la tienda, en **el 100% de los productos**. No lo causó regenerar el cliente (la app vieja ya recibía los 4 precios e ignoraba el campo); regenerar es lo que dio el campo para arreglarlo.
- Fix: constante `TiendaPage.PasarelaPlataforma` (`#if IOS→Apple / ANDROID→Google / else→Interbancario`), usada para elegir el precio (`Tipo == Publico && Pasarela == PasarelaPlataforma`, con fallback al primer Público para no degradar a 0) tanto en el `MontoCompra` como en el display de respaldo. De paso elimina el mapeo plataforma→pasarela que estaba triplicado.
- Verificado contra el catálogo real (`GET /api/ecommerce/categorias/full` responde **anónimo**, útil para diagnosticar sin token).

**Otros hallazgos:**
- El swagger renombró endpoints de carrito (`/carrito/cuentafiscal/{id}` → `/carrito/pendientes/{cfid}`, nuevos DELETE `/carrito/{carritoId}` y POST `/carrito/cuentafiscal`), pero la app **no los usa** (solo `Full`, `Verificar`, `Completar`, `Cupones`, `Aplicar`) → sin impacto. `distribuidorId` (CRM/Transcript) y `cuponBienvenida` (Identidad) son aditivos.
- `MotivoEstado` ganó `ErrorPortal`; `UsoCfdiOErrorConverter` tiene arm `_ => "Error"` → no truena, pero muestra mensaje genérico. Falta agregarle su texto.
- ✅ **`paginado` — regresión confirmada y corregida (era un parche manual perdido).** El `nullable: true` de `paginado` NO lo genera el backend: se agrega **a mano** al swagger (lo hizo `cbf0e4d`, 20-mar-2026). La re-descarga de julio lo borró de los **5** lugares que lo tenían en Transcript. Sin él NSwag genera `Required.DisallowNull` y Newtonsoft **truena al deserializar** si el back responde `"paginado": null` → listados caídos. Restaurados los 5 + parchados 4 que **nunca** lo tuvieron (`BusquedaCaptura` en Transcript; `Busqueda`, `CuentaClienteResultadoPaginado`, `CuentaUsuarioResultadoPaginado` en Identidad — este último lo usa `EquipoViewModel`). **9/9 parchados.** Probado: el único efecto en el generado es `Required.DisallowNull` → `Required.Default` (relajación pura, no puede romper nada). Procedimiento y check automatizado quedaron documentados en **CLAUDE.md** para que no se vuelva a perder.
- ⚠ **Trampa de depuración:** `TiendaPage.xaml.cs` loguea el payload con `System.Text.Json.JsonSerializer.Serialize(comprobante)`, que ignora los atributos de Newtonsoft → el log muestra `"PasarelaPago":2` mientras el wire real manda `"pasarelaPago":"Apple"`. El log **no** refleja lo que se envía; no fiarse de él al diagnosticar.

**Pendiente:**
- Probar compra real en dispositivo (Android/TestFlight) — el build verde no prueba que acredite.
- **Reportar al backend precios que se ven mal capturados:** `AUTOSERVICIO50` Google **$1510** vs Apple $150 (10x, dedazo); `COLABORACION250` Apple $1220/Google $1199 vs Interbancario $575 (idénticos a los de `CAPTURA250`, parecen copy-paste); `BIENVENIDA15` $2349 (igual que `CAPTURA500`).
- Sigue abierta la **auditoría de IAP** (12 hallazgos, varios críticos de dinero real: `/completar` no revalida el recibo contra la tienda, sin manejo de reembolsos S2S). Uno de ellos (el backend debe ignorar el `MontoCompra` del cliente y tomar el precio server-side) haría redundante el fix de precios, pero no lo sustituye mientras no exista. Está previsto rehacerla y corregir lo reportado. **El documento NO vive en el repo a propósito** (`docs/` está en `.gitignore`: detalla vulnerabilidades sin corregir); pídeselo a Beto.

---

## 2026-07-13 — Visor PDF: overlay de descarga, título oculto y fix tamaño iOS

**Hecho:**
- Nuevo `Views/CargandoPopup` (toolkit `Popup` con spinner + scrim, `PageOverlayColor #66000000`, no descartable). En `LoteCapturaCardView.DescargarYCompartir` se muestra a pantalla completa **mientras se descarga** el archivo (se conserva además el mini-spinner del botón vía `SetBusy`), y se cierra antes de navegar al visor o abrir la hoja de compartir. Aplica a los 3 botones (PDF/XML/cámara). Cierre robusto: en `finally` best-effort, sin doble cierre.
- `PaginaVisorPdfPropio.Titulo`: ya NO asigna `Title` (solo guarda `_nombreArchivo` para guardar/compartir). El nombre de las capturas es un número (`captura_12345.pdf`) y se veía raro en la barra superior; ahora queda vacía (se conserva el botón de regreso).
- **Fix documento diminuto en iOS (causa raíz REAL, resuelta y verificada en dispositivo).** Tres capas, en orden de descubrimiento:
  1. *Ancho de despliegue:* se calculaba `MainDisplayInfo.Width / Density` (en iOS `Width` viene en puntos → re-dividir por densidad dejaba ⅓ del tamaño). Ahora `_anchoBaseDips` sale del ancho REAL del lienzo vía `Lienzo.SizeChanged` + debounce (siempre DIPs); `_anchoPxObjetivo = ancho × densidad × Multiplicador` (densidad solo como nitidez). Confirmado por log: `ancho=390dips densidad=3`.
  2. *Frame de la página:* cada página se envuelve en un `Grid` de tamaño fijo (`WidthRequest`/`HeightRequest`) y el `Image` lo rellena. En iOS un `Image` con fuente async (`FromStream`) + `AspectFit` dentro de un stack auto-medido no aplica de forma fiable su propio tamaño (el frame colapsa). `ActualizarPill` ahora itera los contenedores (`View`), no `Image`.
  3. **La verdadera causa:** en `ServicioRenderPdf` (iOS) `GetDrawingTransform` hacia un rect **en píxeles** NO ampliaba la página → se dibujaba a ~1:1 en puntos, diminuta dentro de un lienzo grande (blanco sobre fondo blanco = parecía flotar). Fix: `ScaleCTM(ancho/anchoPt)` explícito puntos→píxeles y `GetDrawingTransform` mapea solo a un rect del tamaño visual **en puntos** (conserva el `/Rotate` intrínseco). Diagnóstico: se pintó el fondo del render de azul y se confirmó que el contenido quedaba diminuto rodeado de azul. Android intacto (su `PdfRenderer` ya escala al bitmap).

**Pendiente:** probar en iOS el resto del visor (zoom/pan, rotar ±90°, multipágina/pill, restaurar); descarga lenta → overlay → visor con spinner; compartir PDF/XML; caso sin conexión.

---

## 2026-07-11 — Widget Android "Capturar ticket": correcciones + rediseño (2 widgets)

**Correcciones al flujo** (probadas en dispositivo; flujo: widget → `MainActivity` → `DeepLinkHandler.NavegarACaptura` → `PaginaCaptura` con `tipo=FacturaIndividual`):
- `MainActivity.HandleIntent(intent, desdeOnCreate)`: consume el extra (`RemoveExtra`, evita re-disparo al `Recreate()`) y descarta la re-entrega desde Recientes (`LaunchedFromHistory`) **solo en OnCreate** — ⚠ hallazgo: algunos launchers marcan ese flag también en taps legítimos vía `OnNewIntent`; filtrarlo ahí rompe el widget en caliente.
- `DeepLinkHandler.NavegarACaptura`: sin sesión conserva la intención como link pendiente y `CoordinadorSesion.NavegarAsync(AppShell)` la reprocesa tras login (`ProcesarLinkPendiente()`). Espera de `Shell.Current` con reintentos (20×250ms). Guard anti-duplicados si `PaginaCaptura` ya es la página actual.
- `FacturacionPage.TieneCreditos`: considera créditos Captura **o** Autoservicio (antes solo Captura).
- `PaginaCaptura`: fix fuga — suscripción a `AppState.PropertyChanged` movida de lambda-en-constructor a handler en `OnAppearing`/`OnDisappearing`.
- `PendingIntentFlags.UpdateCurrent|Immutable` unificado (minSdk 23).

**Rediseño — ahora hay 2 widgets** (elegidos por el usuario de una galería dev de 6 propuestas, ya eliminada):
- `WidgetCaptura` (3×1, redimensionable): card con logo + badge de cámara (círculo oscuro, cámara amarilla, aro blanco), "Capturar ticket" / "Toca y fotografía tu ticket", chevron. **Temática**: card blanca (values) / oscura #1e1e1e (values-night). Bloque de logo 42dp para caber en 1 celda sin recorte.
- `WidgetCapturaCompacto` (1×1, nuevo provider): logo 48dp + badge + etiqueta "Capturar" blanca con sombra; fijo en ambos temas. Reusa `WidgetCaptura.ActualizarWidget(…, layoutId)`.
- Recursos: `widget_card`/`widget_badge`/`ic_widget_chevron`/`ic_widget_camera` (amarillo), colores `widget_*` renovados en values/values-night, `previewLayout`+`description` en ambos providers (strings.xml).

**Decisiones vigentes:**
- Widget sin créditos → abre igual (la página muestra "Sin créditos" y bloquea envío).
- Widget sin sesión → retoma la intención y abre captura tras el login.

---

## 2026-07-10 — Visor de PDF de capturas: visor PROPIO (único y definitivo)

**Contexto:** esta app **solo corre en Android e iOS** (los TFM de Windows quedan solo para dev). El visor replica el de la app de escritorio: documento a pantalla completa sobre fondo oscuro (#141414) y botones flotantes cuadrados redondeados (Primary/OnPrimary, íconos **FluentUIFilled**). Historia: se probó PDF.js en HybridWebView (no funcionó en dispositivo) y `Eightbot.MauiNativePdfView` (funcionaba pero sin rotación) — **ambos eliminados**; queda solo el visor propio.

**Hecho:**
- **Visor propio** (`Pages/VisorPdf/PaginaVisorPdfPropio`, abierto desde el ícono de cámara de `LoteCapturaCardView` cuando el contenido es PDF por magic bytes `%PDF`): servicio `Services/Pdf/IServicioRenderPdf`/`ServicioRenderPdf` (singleton DI) renderiza páginas a JPEG con APIs del sistema — `android.graphics.pdf.PdfRenderer` (Android) y `CoreGraphics.CGPDFDocument` + `GetDrawingTransform` (iOS) — sin dependencias; rotación del usuario (0/90/180/270) en código compartido con SkiaSharp (patrón `NormalizarOrientacionExif`). Render a ~2.5× ancho de pantalla (tope 4096 px/lado), fondo blanco explícito, `Task.Run` + cancelación en `OnNavigatedFrom`.
- **Interacción por transforms, sin ScrollView** (el ScrollView se comía el pinch): un `Grid` "Lienzo" opaco recibe TODOS los gestos (pinch + pan + doble tap; el contenedor de páginas es `InputTransparent` con cascade) y el zoom/paneo se aplican como `Scale`/`Translation` sobre el contenedor con clamps (`MaxTx/MaxTy`); zoom alrededor del centro (la traslación escala con el factor relativo); posición inicial = inicio del documento (`_ty = MaxTy()`).
- Controles: zoom ± (paso 1.25, 1–4), pinch (en vivo), doble tap 1x/2x, restaurar (zoom 1 + rotación 0), rotar ±90° (re-render sub-segundo), pill "n / N" (calculada desde la traslación), descargar (`FileSaver`) y compartir (siempre el PDF original).
- **Eliminado el visor nativo**: página `PaginaVisorPdf`, ruta, botón ⇄, paquete `Eightbot.MauiNativePdfView` y `UseMauiNativePdfView()`; **minSdk Android revertido 24 → 23** (el 24 era exigencia de los AAR de ese paquete). CLAUDE.md actualizado.

**Decisiones tomadas:**
- Visor propio elegido tras evaluación en dispositivo; los PDFs son ligeros y de resolución acotada (los genera la app: foto→PDF 1 página con OpenCV/normalización), así que re-renderizar al rotar es barato.
- Recordatorio: capturas viejas (JPEG, pre poc/pdf) comparten en vez de abrir visor; probar con capturas recientes.

**Pendiente / próximos pasos:**
- Probar en dispositivo (equipo compila/corre; sin builds de Claude por locks de `obj\`): pinch/zoom ±/doble tap, paneo, rotar ×4, restaurar, descargar, compartir, multipágina (pill), PDF corrupto (toast+regreso), y en iOS validar el render (PDFKit/CG).
- Si se desea, reusar el visor para el botón PDF del CFDI (`BtnPdf`): mismo bloque condicional en `DescargarYCompartir`.

---

## 2026-07-06 — Aviso de nueva versión disponible (backend-driven)

**Hecho:**
- Nuevo `Services/ServicioActualizacion.cs` (`IServicioActualizacion`, singleton en DI): al arrancar (`App.OnStart`, fire-and-forget con delay de 3s) consulta `GET https://api.contabee.mx/api/identity/app/version-movil` y compara contra `AppInfo.Current.Version`:
  - `< versionMinima` → popup **obligatorio** (solo botón "Actualizar").
  - `< versionRecomendada` → popup "Ignorar / Actualizar" vía `IServicioAlerta`. "Ignorar" guarda la versión en `Preferences` (`Actualizacion_VersionIgnorada`) para no repetir el aviso de esa misma versión.
  - "Actualizar" abre la tienda (`Launcher`): URLs del backend con fallback a Play Store / App Store (`id6761437536`).
- Contrato de respuesta: `{ versionMinima, versionRecomendada, urlAndroid, urlIos, mensaje }` (todo opcional; `mensaje` reemplaza el texto default del popup).
- **Fallback provisional a tiendas** mientras el backend regrese 404: iOS consulta iTunes Lookup (verificado funcionando); Android scrapea la versión del HTML de Play Store. El fallback solo produce aviso "amable", nunca obligatorio. El backend siempre tiene prioridad.

**Decisiones tomadas:**
- **El endpoint del backend AÚN NO EXISTE ni se deployará junto con este cambio.** El servicio falla en silencio, así que el front puede publicarse ya; cuando el back exponga el endpoint la feature se activa sola sin nueva release.
- **Hallazgo:** la ficha de Play Store de `mx.contabee.app` regresa 404 (app en testing cerrado) → el fallback Android no hará nada hasta que la ficha sea pública; iOS sí funciona desde ya.

**Pendiente / próximos pasos:**
- Implementar el endpoint en el pod identity del backend (spec entregada: controller `[Route("app")]`, `GET version-movil`, `[AllowAnonymous]`, valores desde configuración).
- Probar en dispositivo cuando el endpoint exista (incluye caso obligatorio).

---

## 2026-06-26 — Fix: listados con datos de la cuenta fiscal anterior al cambiar de cuenta

**Bug:** Al cambiar de cuenta fiscal, las pestañas de listado (Facturación, Devoluciones, Comprobaciones) seguían mostrando los resultados de la cuenta anterior (son singletons embebidos en `MainTabbedPage` que cachean resultados).

**Hecho:**
- `MainTabbedPage`: reacciona a la transición de `AppState.EstaActualizandoCF` `true → false` → invalida el caché de las 3 páginas (`InvalidarConsulta()`) y reactiva la pestaña visible.

**Decisiones tomadas:**
- Se escucha `EstaActualizandoCF` (no `CuentaFiscalActual`) para evitar una carrera con la recarga de licencia/usuarios.
- **Hallazgo clave (sigue vigente):** las pestañas viven como `Content` dentro de `MainTabbedPage`; su `OnAppearing` NO se dispara al volver de una página navegada. El hook correcto es `OnTabActivated()`.

---

## Pendiente acumulado

- **Tarjetas (backend + frontend):** Integración CouchDB completa. Falta probar flujo completo en dispositivo con backend levantado y verificar migración desde `SecureStorage`.
- **Widget iOS** equivalente al widget Android de captura (requiere Swift + WidgetKit).
- **Capturas — filtro "recién creado":** la ventana por `FechaCreacion` es heurística (±min); si el reloj del dispositivo difiere mucho del servidor podría fallar; vigilar.

---

## Plantilla para nuevas entradas

```
## YYYY-MM-DD — Título corto de la sesión

**Hecho:**
- ...

**Decisiones tomadas:**
- ...

**Pendiente / próximos pasos:**
- ...
```
