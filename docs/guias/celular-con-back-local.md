# Correr la app en un celular contra el backend de esta PC

Para probar cambios del backend sin publicarlos. Funciona con un Android conectado por USB o con el emulador.

**iOS no puede:** no hay un equivalente a `adb reverse`, y ecommerce solo escucha en la propia PC. En iOS usa el ambiente `Desarrollo`.

## Cómo funciona

La app en ambiente `Local` llama a `https://localhost`, un puerto por servicio. En el celular, `localhost` es el propio celular; `adb reverse` manda esos puertos a la PC por el cable. El certificado de desarrollo de .NET no es válido para Android, así que `ConHandlerNativo()` (en `MauiProgram.cs`) lo acepta, solo en ambiente `Local` y solo para `localhost`.

| Servicio | Puerto | Proyecto en `contabee-transcript-backend` |
|---|---|---|
| identity | 7001 | `src/pods/identity/contabee.api.identity` |
| crm | 8002 | `src/pods/crm/contabee.api.crm` |
| transcript | 8004 | `src/pods/transcript/contabee.api.transcript` |
| ecommerce | 8006 | `src/pods/ecommerce/generic.ecommerce.api` |

El servicio de correos (8001) no se levanta aquí: sin él, no llegan los correos, como los de Invitar.

## Una sola vez por PC

- Los dos repositorios en la misma carpeta: `contabee-movil` y `contabee-transcript-backend`.
- Certificado de desarrollo: `dotnet dev-certs https --trust`.
- MySQL (3306), con las bases del backend, y el emulador de Cosmos (8081).
- Claves en user-secrets de cada servicio. Las pone la persona; nunca van en este repositorio, que es público. Los detalles están en `http/local-test/README.md` del backend.
- En el celular: opciones de desarrollador, con la depuración USB aceptada para esta PC.

## Cada vez

1. **Enciende el backend.** Compila los 4 servicios y abre una ventana por cada uno:

   ```powershell
   powershell -ep Bypass -File scripts\local\levantar-local.ps1
   ```

   También se pueden arrancar juntos desde Visual Studio, con su perfil `https`. El perfil importa: la app solo usa https.

2. **Conecta el celular y revisa los servicios.** Cuando las 4 ventanas digan `Now listening on`:

   ```powershell
   powershell -ep Bypass -File scripts\local\levantar-local.ps1 -SoloCelular
   ```

   Los 4 puertos deben decir "responde". La conexión se pierde al quitar el cable: repite este paso.

3. **Apunta la app al ambiente local.** En `ContaBeeMovil/Services/ServicioConfiguracion.cs`:

   ```csharp
   private const TipoConfiguracion AMBIENTE_ACTIVO = TipoConfiguracion.Local;
   ```

4. **Corre la app** desde Visual Studio, con el celular como destino. La sesión de producción no sirve aquí: la persona inicia sesión con un usuario que exista en la base local.

## Al terminar

**Regresa `AMBIENTE_ACTIVO` a `Produccion`.** Una app publicada con `Local` no se conecta a nada. Antes de un commit, esto no debe mostrar cambios:

```bash
git diff HEAD -- ContaBeeMovil/Services/ServicioConfiguracion.cs
```

Vuelve a instalar la app en el celular; si no, sigue buscando el backend de la PC. Cierra las ventanas de los servicios.

## Si algo falla

| Síntoma | Qué revisar |
|---|---|
| La app dice que no hay conexión | Corre el paso 2. Lo más común es que se haya soltado el cable. |
| Los puertos responden, pero la app no conecta | `AMBIENTE_ACTIVO` sigue en `Produccion`, o la app instalada es anterior al cambio. |
| crm o ecommerce no arrancan | El emulador de Cosmos está apagado. |
| Falla la compilación por archivos bloqueados | Visual Studio está corriendo ese servicio. Avisa a la persona; no cierres sus procesos. |
| Respuesta 500 con una columna que no existe | A la base local le faltan migraciones del backend. |
| 401 con todo encendido | Un servicio se arrancó sin el perfil `https`, o la sesión es de otro ambiente: cierra sesión y entra de nuevo. |

Para ver los errores de la app: Acerca de → Logs, con el modo desarrollador activo.
