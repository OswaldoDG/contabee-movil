---
paths:
  - "ContaBeeMovil/Services/IAP/**"
  - "ContaBeeMovil/Pages/Tienda/**"
  - "Contabee.Api/ServicioEcommerce.cs"
---

# Tienda y compras (dinero real)

Un error aquí cobra sin acreditar. Todo cambio necesita una compra de prueba en Android y en iOS antes de publicar.

## Flujo

`TiendaPage` → tienda del sistema (`ServicioIAP`) → `VerificarCompraIAP` → `CompletarCompraIAP` → `ConsumirCompraAsync`.

- **Consume solo después de que el backend complete.** Si algo falla antes, la compra va a la cola local con `GuardarPendiente`.
- `ServicioReconciliacionIAP` reintenta la cola al arrancar, al reanudar y al abrir la Tienda. Solo saca una compra cuando quedó acreditada y consumida.
- `ResultadoCompra` distingue cancelada, sin conexión, pendiente y error. No los juntes.
- Conserva la protección contra doble toque (`_comprando`).

## Precios y catálogo

- El catálogo trae un precio **por pasarela**. Elige con `PasarelaPlataforma`, nunca el primero de la lista.
- `MontoCompra` lleva el cobro real que reporta la tienda.
- La compra espera el catálogo fresco (`AsegurarCatalogoFrescoAsync`). El guardado solo sirve para mostrar.
- No repintes la Tienda cuando llega el catálogo fresco: pintar consulta la tienda del sistema y puede cruzarse con una compra.
- Los nombres de imagen de `Resources/Images/item-shop/` se arman en código (`ImagenParaUnidades`). Que no aparezcan en una búsqueda no significa que sobren.

## Quién compra

Solo el usuario primario de la cuenta fiscal (`AppState.PuedeComprarCreditos`). Valida justo antes del cobro, porque el RFC se puede cambiar dentro de la Tienda.
