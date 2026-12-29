---
paths:
  - "ContaBeeMovil/Pages/Captura/**"
  - "ContaBeeMovil/Pages/Camara/**"
  - "ContaBeeMovil/Pages/VisorPdf/**"
  - "ContaBeeMovil/Services/Camara/**"
  - "ContaBeeMovil/Services/Documento/**"
  - "ContaBeeMovil/Services/Horario/**"
  - "ContaBeeMovil/Services/Pdf/**"
  - "ContaBeeMovil/Services/Permisos/**"
  - "ContaBeeMovil/Views/Mascota*"
---

# Captura de tickets

## Horario de captura

- ContaBee captura de lunes a viernes de 9:00 a 18:00, **hora central de México**, salvo feriados. En los últimos 3 días del mes aplica todos los días.
- Usa `IServicioHorarioCaptura`, no la hora del celular.
- El aviso **solo informa, nunca bloquea** el envío, y aplica solo al crédito de Captura.
- Para probarlo: activa el modo desarrollador (10 toques a la versión en Acerca de) y toca el título "Captura" para simular horarios.
- **Urgente** se puede marcar hasta las 20:00 centrales. Si ya estaba marcado, se envía como urgente aunque pase esa hora: se atiende primero al reanudar.
- El aviso sale una vez por lote y se queda hasta que el usuario lo cierre.

## Pantalla

- `NotificarPanelCentral()` recalcula juntas las visibilidades. Llámalo donde cambien las fotos o el crédito activo.
- En iOS (revisado en MAUI 10.0.60) las fotos no siguen solas al espacio libre: un `ScrollView` en fila `Auto` no avisa cuando su contenido se encoge (`OnMasOpcionesTapped` lo pide) y el `CarouselView` no reacomoda sus celdas (`OnZonaCapturasSizeChanged` lo hace).
- `ResumenOpcionesAvanzadas` muestra lo activo cuando "Más opciones" está cerrado. No lo quites: esas opciones cambian el CFDI.

- Las barras de botones miden 60 de alto. Si cambian, ajusta `MargenInferiorAviso` y `MargenInferiorFlyout`: de ahí salen el lugar de la mascota y el de "Quién captura".
- El aviso de horario tiene dos diseños: el clásico (mascota), que ven todos, y el nuevo (franja y ventana "Confirmar envío"), solo con el modo desarrollador.

## Visor de fotos

- `VisorImagenPage` se abre como ventana (`PushModalAsync` sin animación), no con navegación: revisar varias fotos tiene que ser rápido. `_viendoFotos` evita que abrirlo y cerrarlo vuelva a pedir la licencia o quite el aviso de la mascota.
- Android carga una `Image` al tamaño con que se muestra: con zoom sale borrosa. Por eso al ampliar se pone encima una copia más grande, solo de la foto actual.
- `PinchGestureUpdatedEventArgs.Scale` es una proporción en Android y una suma en iOS (revisado en MAUI 10.0.60).

## Permisos

- Pide los permisos con `IServicioPermisos`: vuelve a pedirlos en cada intento y ofrece abrir Ajustes si la negación es permanente.

## QR

- `QRPage` procesa un solo QR y cierra una sola vez. No quites el lector del `Grid` al cerrar: truena la app.

## PDF

- El visor es propio (`PaginaVisorPdfPropio` + `ServicioRenderPdf`) y usa las APIs del sistema. PDF.js y un visor de terceros ya se probaron y se descartaron.
- Los gestos van sobre el `Grid` "Lienzo", sin `ScrollView`, porque este se come el gesto de zoom.
- Las capturas viejas son JPEG: se comparten en lugar de abrirse en el visor.
