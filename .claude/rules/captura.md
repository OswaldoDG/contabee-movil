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
- `ResumenOpcionesAvanzadas` muestra lo activo cuando "Más opciones" está cerrado. No lo quites: esas opciones cambian el CFDI.

## Permisos

- Pide los permisos con `IServicioPermisos`: vuelve a pedirlos en cada intento y ofrece abrir Ajustes si la negación es permanente.

## QR

- `QRPage` procesa un solo QR y cierra una sola vez. No quites el lector del `Grid` al cerrar: truena la app.

## PDF

- El visor es propio (`PaginaVisorPdfPropio` + `ServicioRenderPdf`) y usa las APIs del sistema. PDF.js y un visor de terceros ya se probaron y se descartaron.
- Los gestos van sobre el `Grid` "Lienzo", sin `ScrollView`, porque este se come el gesto de zoom.
- Las capturas viejas son JPEG: se comparten en lugar de abrirse en el visor.
