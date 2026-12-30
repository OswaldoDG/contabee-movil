# Modo de trabajo: la IA maneja el celular

Para revisar pantallas, buscar fallas o mejorar el diseño sin que la persona tenga que mover la app y tomar fotos. La IA navega en un Android conectado por USB, toma fotos, corrige el código y vuelve a revisar.

## Permiso

Conectar el cable no es permiso. Antes de empezar, la persona dice que sí a este modo y a estas reglas. El permiso vale para esa tarea.

1. **Solo ContaBee.** Si otra app, una notificación o la pantalla de bloqueo queda al frente, detente y avisa.
2. **Permitido:** navegar, abrir ventanas, cambiar entre claro y oscuro, y escribir datos de prueba sin guardarlos.
3. **Pregunta cada vez** antes de enviar, comprar, crear, editar, eliminar o cerrar sesión.
4. **No escribas contraseñas.** La persona inicia sesión.
5. **No desinstales la app ni borres sus datos.** Instalar encima (`adb install -r`) sí conserva la sesión.
6. **No leas nada más del celular:** ni otras apps, ni ajustes, ni el registro del sistema (`logcat`), salvo que la persona lo pida.
7. **Las fotos muestran datos reales.** Se guardan fuera del repositorio, que es público. No las agregues a un commit ni las subas a ningún servicio.
8. Si un toque cae donde no debía, dilo, aunque no haya pasado nada.

## Herramientas

Necesitan `adb` (viene con el SDK de Android) y Python, sin paquetes extra. Los scripts encuentran `adb` solos; para los comandos directos, si no está en el PATH, está en `C:\Program Files (x86)\Android\android-sdk\platform-tools`.

```bash
python scripts/celular/cel.py ver                                  # qué hay en pantalla
python scripts/celular/cel.py toca:Filtros espera:1 foto:filtros   # varias acciones seguidas
python scripts/celular/cel.py prueba                               # revisa el filtro, sin celular
powershell -ep Bypass -File scripts/celular/junta.ps1 claro,oscuro # une fotos en una sola imagen
```

Todas las acciones están al inicio de `cel.py`. Antes de cada paso confirma que ContaBee está al frente, y se niega a tocar textos como "Enviar", "Comprar" o "Cerrar sesión". Si se detiene con `ALTO`, no lo rodees con `adb` directo: mira una foto y, si la acción hace falta, pregunta.

Para abrir la app (en Git Bash):

```bash
MSYS_NO_PATHCONV=1 adb shell monkey -p mx.contabee.app -c android.intent.category.LAUNCHER 1
```

### Lo que el filtro no ve

- **Los interruptores.** No los reconoce como prohibidos; míralos en una foto antes de tocar cerca.
- **Los íconos sin texto.** Un lápiz o un bote de basura pasan el filtro.
- **Las pantallas con animación continua**, como el aviso de la mascota en Captura: Android no deja leerlas y `ver` se queda esperando. Usa un límite de tiempo y guíate por la foto.
- **La esquina 49,126** (flecha o menú) no se revisa. Esa medida es de una pantalla de 720×1612; en otro celular, usa `ver` y no copies coordenadas.

## Cómo trabajar

1. **Mira primero.** `ver` y `foto` antes de tocar. Nunca toques a ciegas: una vez el toque cayó en "Cerrar sesión" y otra abrió la ventana de compartir de Android.
2. **Recorre todo antes de corregir.** Anota las fallas de cada pantalla en claro y en oscuro, con listas vacías, textos largos y el teclado abierto. Une las fotos para compararlas.
3. **Presenta la lista** de fallas y mejoras. La persona elige qué se corrige; el diseño lo decide ella. Si hay varias opciones, muéstralas en imagen.
4. **Corrige** con las reglas de `.claude/rules/`, sobre todo `ui.md`. Compila y corre las pruebas.
5. **Instala la versión nueva** (abajo) y revisa en el celular solo lo que cambió, en claro y en oscuro.
6. **Reporta** qué viste en el celular y qué solo compiló. La persona da el cambio por bueno. El commit y el push, solo cuando lo pida.

El celular y la persona son uno a la vez: si ella lo está usando, espera a que diga que está libre y en qué pantalla lo dejó.

## Instalar sin estorbar a Visual Studio

Compila en una copia aparte, para no tocar `obj\` ni la restauración de la carpeta principal. En Git Bash, desde la raíz del repositorio:

```bash
COPIA=../contabee-celular
git worktree add --detach "$COPIA"
git diff HEAD --binary > ../cambios.patch
git -C "$COPIA" apply "$(cd .. && pwd -W)/cambios.patch"   # omítelo si no hay cambios sin commit
cd "$COPIA"
dotnet build ContaBeeMovil/ContaBeeMovil.csproj -c Release -f net10.0-android \
  -p:ContaBeeAndroidOnly=true -p:AndroidPackageFormat=apk -p:RuntimeIdentifier=android-arm64 -v:q --nologo
adb install -r ContaBeeMovil/bin/Release/net10.0-android/android-arm64/mx.contabee.app-Signed.apk
```

- Tarda unos 8 minutos. Los archivos nuevos sin commit no van en el parche: cópialos a mano.
- Usa Release. La versión que instala Visual Studio (Debug) es unas 2 veces más lenta y no sirve para juzgar la velocidad.
- Si `adb install -r` falla por la firma, detente: arreglarlo exige desinstalar, y eso borra la sesión. Pregunta.
- La compilación modifica `packages.android.lock.json` en la copia; no lo lleves a un commit.
- Al terminar, desde la carpeta principal: `git worktree remove --force ../contabee-celular` y borra `../cambios.patch`.

## Lo que este modo no cubre

- iOS: se prueba a mano o en una Mac.
- Compras reales, inicio de sesión, cámara y correos: los prueba la persona.
- Para usarlo contra un backend que corre en la PC, sigue antes [celular-con-back-local.md](celular-con-back-local.md).
