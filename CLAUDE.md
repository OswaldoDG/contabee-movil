# ContaBee Movil: guía para trabajar con IA

App móvil de facturación fiscal y contabilidad para México (personas físicas y pequeñas empresas). Android e iOS; Windows solo sirve para desarrollo.

Al empezar, lee también `CONTEXT.md` (estado actual y pendientes). Las reglas por tema están en `.claude/rules/` y se cargan solas al tocar los archivos de cada una.

## Reglas que siempre aplican

- **Beto compila, corre y prueba la app.** Claude puede compilar para detectar errores, pero no ejecuta la app (salvo en el modo de `docs/guias/manejar-el-celular.md`) ni da un cambio por verificado: entrega el código y dice qué probar.
- **Código en español**: clases, métodos, variables, textos y commits.
- **El repositorio es público.** No escribas aquí claves, datos de clientes ni detalles de vulnerabilidades sin corregir.
- Reutiliza lo que ya existe antes de crear un helper, popup o servicio nuevo. Busca en `Helpers/`, `Views/` y `Services/`.
- No dejes código "por si acaso": lo que ya no se usa se borra; el historial está en git.

## Compilar

```bash
dotnet build ContaBeeMovil/ContaBeeMovil.csproj -t:Compile -f net10.0-android -v:q --nologo
```

- Si falla por archivos bloqueados en `obj\`, Visual Studio los tiene abiertos: avisa a Beto, no cierres procesos.
- No uses `-p:ContaBeeAndroidOnly=true` en local, porque rompe la restauración de Visual Studio. Si fue necesario, corre después `dotnet restore` completo.
- iOS solo se compila en Mac o en GitHub Actions.
- Pruebas: `dotnet test ContaBeeMovil.Tests`. Solo cubre lógica sin MAUI: el archivo se enlaza en su `.csproj`.

## Trabajar con el celular

- Correr la app en un celular contra el backend de esta PC: `docs/guias/celular-con-back-local.md`. `AMBIENTE_ACTIVO` nunca se sube en `Local`.
- Manejar el celular para revisar pantallas o diseño: `docs/guias/manejar-el-celular.md`. Solo si Beto lo autoriza para esa tarea.

## Mapa del código

| Ruta | Contenido |
|---|---|
| `ContaBeeMovil/` | App .NET MAUI 10 |
| `ContaBeeMovil/Pages/` | Pantallas. La raíz tras el login es `MainTabbedPage` |
| `ContaBeeMovil/Views/` | Popups y vistas reutilizables |
| `ContaBeeMovil/Services/` | Servicios, registrados en `MauiProgram.cs` |
| `ContaBeeMovil/Services/Device/AppStateService.cs` | `AppState`: estado global (sesión, cuenta fiscal, créditos) |
| `ContaBeeMovil.Tests/` | Pruebas automáticas (xUnit) |
| `Contabee.Api/` | Acceso al API; los clientes se generan al compilar desde `swagger/` |
| `ContaBeeShareExtension/` | Extensión de compartir de iOS |
| `docs/specs/` | Diseño y decisiones de los cambios grandes |
| `docs/guias/` | Guías paso a paso para trabajar con el celular |
| `scripts/local/`, `scripts/celular/` | Backend en esta PC y manejo del celular; se usan desde las guías |
| `scripts/release/`, `.github/workflows/` | Generación y envío a tiendas |

Las versiones de paquetes y de la app están en `ContaBeeMovil.csproj`; la del SDK, en `global.json`. No las copies aquí.

**Patrón de pantallas:** el code-behind hace de ViewModel, o hay un `*ViewModel.cs` junto a la página con CommunityToolkit.Mvvm. No existe carpeta `ViewModels/`.

## Servicios obligatorios

Nunca uses `DisplayAlert`, `Console.WriteLine`, `Debug.WriteLine` ni toasts de terceros.

| Para | Usa |
|---|---|
| Aviso breve | `IServicioToast.MostrarAsync(mensaje, ToastIcono, ToastPosicion)` |
| Confirmación o alerta | `IServicioAlerta.MostrarAsync(titulo, mensaje, ...)`, devuelve `bool` (usa `AlertaPopup`) |
| Logs | `IServicioLogs`: `Info`, `Warn`, `Error` |
| Pedir permisos | `IServicioPermisos` |
| Caché de consultas | `CacheConsultas` |

Un `catch` siempre deja registro en `IServicioLogs`; mostrar un toast no lo sustituye.

## Tipos de crédito

| Crédito | Captura el ticket | Genera el CFDI |
|---|---|---|
| **Captura** | El usuario | ContaBee |
| **Autoservicio** | El usuario | El usuario, desde la app de escritorio |
| **Colaboración** | No aplica | No aplica; permite crear una comprobación o una devolución |

## Git

- Ramas de trabajo → `release*` → `main`. La rama de release activa está en `CONTEXT.md`.
- Haz commit o push solo cuando Beto lo pida. El push no publica nada en las tiendas.
- Backend: `c:\dev\contabee\contabee-transcript-backend` (ASP.NET Core). Si un cambio depende de él, dilo.

## Specs y planes

- Función nueva o cambio grande: primero el spec en `docs/specs/AAAA-MM-DD-tema.md`, aprobado por Beto antes de programar. Se versiona con el código.
- El plan va en `docs/planes/`, que git ignora. Se borra al integrar el cambio.
- Estas rutas sustituyen a `docs/superpowers/`. Un arreglo chico no lleva spec ni plan.

## Mantener esta documentación

- `CONTEXT.md`: solo lo vigente, máximo 100 líneas. Al terminar un cambio relevante, actualiza el estado y borra lo resuelto.
- Una trampa o decisión que deba durar va en la regla de su tema, en una o dos líneas y con el motivo.
- Lo que el código ya deja claro no se documenta.
