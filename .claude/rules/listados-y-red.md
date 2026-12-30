---
paths:
  - "ContaBeeMovil/Helpers/CacheConsultas.cs"
  - "ContaBeeMovil/Services/AuthHandler.cs"
  - "ContaBeeMovil/Services/InterruptorApi.cs"
  - "ContaBeeMovil/Services/ServicioSalud.cs"
  - "ContaBeeMovil/Services/Sesion/**"
  - "ContaBeeMovil/Services/ServicioSesion.cs"
  - "ContaBeeMovil/Pages/MainTabbedPage.xaml.cs"
  - "ContaBeeMovil/Pages/FacturacionPage.xaml.cs"
  - "ContaBeeMovil/Pages/Dashboard/**"
  - "ContaBeeMovil/Pages/Devoluciones/**"
  - "ContaBeeMovil/Pages/Comprobaciones/**"
  - "ContaBeeMovil/Pages/Equipo/**"
  - "ContaBeeMovil/Pages/Cupones/**"
---

# Listados, caché y red

## Servidor que se duerme

Azure apaga los servicios tras unos 5 minutos sin uso, y la primera respuesta puede tardar unos 30 segundos (medido el 2026-12-28). Por eso:
- `ServicioSalud` hace ping a los 4 `/health` cada 4 minutos mientras la app está al frente. Si falla, reintenta 3 veces cada 15 s; sin red, espera a que vuelva.
- El pod de correos no va en ese ciclo, por costo: se despierta con `DespertarCorreos()` al entrar a Invitar y a Eliminar cuenta.
- El tiempo límite del API es de 180 s y el de renovar el token, de 45 s. No los bajes.
- `AuthHandler` reintenta los GET ante 502, 503, 504 o fallo de conexión. `InterruptorApi` corta tras 3 fallos seguidos, y solo entonces sale el aviso de sin conexión.
- Lento no es caído: no muestres error solo porque tarda.

## Caché

- `CacheConsultas` guarda la página 1 por pantalla, cuenta fiscal y filtros. Se pinta lo guardado y se actualiza en segundo plano.
- El esqueleto sale al menos 400 ms aunque haya caché; sin eso parecía que el toque no hacía nada.
- Al activar una pestaña o reanudar la app, `ActualizarSiViejoAsync()` refresca en silencio lo que tenga más de `CacheConsultas.Vigencia` (2 minutos): sin esqueleto, sin alertas y sin repintar si no hubo cambios, para no perder el scroll.
- En segundo plano, los créditos se piden con `ActualizarLicenciaAsync()`, nunca con `GetLicenciaAsync()`: esta avisa al usuario si falla.
- Un error temporal del servidor nunca cierra la sesión de quien ya está dentro; solo un 401 sin renovación. Lo decide `CoordinadorSesion.CerrarSesionAsync`.
- Tras volver a Inicio, los créditos esperan 1.5 s: la animación de una compra parte del saldo anterior.
- "No se pudo consultar" no es "no hay": no muestres 0 créditos ni una lista vacía por un error.
- Si la actualización falla y hay datos en pantalla, consérvalos y solo registra el error.
- Tras modificar datos, llama a `CacheConsultas.Invalidar(pantalla)`; en los detalles, a `MarcarListadoModificado()`.
- El Inicio no se invalida, a propósito: sus números se corrigen en su lugar.
- Al cerrar sesión se borra toda la caché, porque contiene datos fiscales. Se borra después de quitar la cuenta, para que una respuesta tardía no la vuelva a llenar.

## Carreras

- Cada búsqueda lleva número de versión. Una respuesta de otro filtro, página o cuenta se guarda, pero no se pinta.
- Para reaccionar a un cambio de cuenta fiscal escucha `AppState.EstaActualizandoCF` (de `true` a `false`), no `CuentaFiscalActual`: esta cambia antes de que termine de cargar la licencia.
- No filtres resultados en la app cuando el total viene del servidor: descuadra el contador y las páginas.
