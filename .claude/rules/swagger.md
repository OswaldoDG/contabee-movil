---
paths:
  - "Contabee.Api/**"
---

# API y swagger

El cliente NSwag no está en git: se genera al compilar (`OpenApiReference` → `Contabee.Api/obj/Servicio*Client.cs`). "Regenerar el cliente" es compilar.

Los JSON de `Contabee.Api/swagger/` tienen **parches a mano que se pierden al volver a descargarlos**. Ya pasó dos veces.

## Parches que hay que volver a aplicar

1. `"nullable": true` en **toda** propiedad `paginado` (9 lugares):
   - `ServicioTranscript.json`: `comunes.busqueda.Busqueda`, 4 de `comunes.busqueda.ResultadoPaginado<T>` y `BusquedaCaptura`.
   - `ServicioIdentidad.json`: `Busqueda`, `CuentaClienteResultadoPaginado` y `CuentaUsuarioResultadoPaginado`.
2. `"nullable": true` en `ServicioCRM.json` → `comunes.respuestas.Respuesta.error`.
3. Rutas agregadas antes de que el backend las publicara. Consérvalas si la descarga no las trae:
   - `ServicioIdentidad.json`: `/usuario/invitar/email`.
   - `ServicioCRM.json`: `/licenciamiento/compartir-creditos` y `CreditosCompartidosDto`.

**Motivo de los `nullable`:** sin ellos, Newtonsoft lanza una excepción cuando el backend responde `null`, y dejan de cargar los listados.

## Comprobación tras descargar

No debe imprimir nada:

```bash
python -c "
import json,glob
for f in glob.glob('Contabee.Api/swagger/*.json'):
    d=json.load(open(f,encoding='utf-8-sig'))
    for k,v in d.get('components',{}).get('schemas',{}).items():
        p=v.get('properties',{}) if isinstance(v,dict) else {}
        if 'paginado' in p and p['paginado'].get('nullable') is not True: print('FALTA nullable:',f,k)
        if 'CRM' in f and k=='comunes.respuestas.Respuesta' and p['error'].get('nullable') is not True: print('FALTA nullable:',f,k,'error')
"
```

## Otras trampas

- Revisa si el backend renombró propiedades o las hizo obligatorias: compila, pero responde 400. Pasó con `pasarelaPago`.
- El backend solo evalúa el primer valor de un filtro por enumeración. Para "Todos", no mandes el filtro.
- Muestra errores según `HttpCode`; `Error.Mensaje` puede traer texto técnico.
- `System.Text.Json` ignora los atributos de Newtonsoft: un log hecho con él no muestra lo que de verdad se envía.
