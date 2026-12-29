using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using AndroidX.Activity;
using Android.OS;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Dev;
using Microsoft.Maui.Platform;

namespace ContaBeeMovil
{
    // Solo vertical: la app no tiene diseño horizontal. Android 16+ ignora este bloqueo en
    // pantallas grandes (tablets/plegables), así que ahí la app puede rotar igual.
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTask,
        ScreenOrientation = ScreenOrientation.Portrait,
        // UiMode: sin él, Android destruye y reconstruye la pantalla al cambiar entre claro y oscuro.
        ConfigurationChanges = ConfigChanges.UiMode | ConfigChanges.ScreenSize | ConfigChanges.Orientation |
                               ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    [IntentFilter(new[] { Intent.ActionView },
        Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
        DataScheme = "contabee",
        DataHost = "contabee.app.link",
        AutoVerify = true)]
    [IntentFilter(new[] { Intent.ActionSend },
        Categories = new[] { Intent.CategoryDefault },
        DataMimeType = "image/*",
        Label = "Compartir a ContaBee")]
    public class MainActivity : MauiAppCompatActivity
    {
        private static bool _pendingWidgetNavigation = false;
        private static UiNightMode? _temaGuardado;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            // Android 15+ (targetSdk 35+) fuerza edge-to-edge; esto lo activa también en
            // versiones anteriores para que se vea igual en todas. MAUI 10 aplica los
            // insets de las barras del sistema (SafeAreaEdges).
            // Debe ir DESPUÉS de base.OnCreate: Enable() crea el DecorView, y si eso pasa antes
            // de que MAUI cambie de Maui.SplashTheme a su tema principal, el fondo del splash
            // (blanco con logo) queda como fondo de la ventana y se asoma al navegar.
            base.OnCreate(savedInstanceState);
            AplicarTemaALaVentana();
            AnimacionEntrada.Preparar(this);
            HandleIntent(Intent, desdeOnCreate: true);
        }

        public override void OnConfigurationChanged(Configuration newConfig)
        {
            base.OnConfigurationChanged(newConfig);
            AplicarTemaALaVentana();
        }

        /// <summary>
        /// Barras del sistema y fondo de la ventana (se asoma al navegar), que Android solo resuelve
        /// al crear la pantalla. Usa el tema de la app y no el de la configuración: si el usuario
        /// eligió uno en el menú, Android avisa aquí con el del celular, que puede ser el contrario.
        /// </summary>
        private void AplicarTemaALaVentana()
        {
            var barraSuperior = SystemBarStyle.Auto(
                Android.Graphics.Color.Transparent, Android.Graphics.Color.Transparent, new TemaOscuroDeLaApp());
            // Los mismos velos que usa EdgeToEdge por defecto.
            var barraInferior = SystemBarStyle.Auto(
                Android.Graphics.Color.Argb(0xE6, 0xFF, 0xFF, 0xFF),
                Android.Graphics.Color.Argb(0x80, 0x1B, 0x1B, 0x1B), new TemaOscuroDeLaApp());
            EdgeToEdge.Enable(this, barraSuperior, barraInferior);
            // Sin esto, Android pone su propio velo blanco detrás de los botones y se nota contra el fondo.
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
                Window!.NavigationBarContrastEnforced = false;

            Window!.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(
                UIHelpers.GetColor("Background").ToPlatform()));
        }

        // Al salir y no al elegir el tema: Android responde con otro cambio de configuración, que
        // trabaría la animación del menú.
        protected override void OnPause()
        {
            base.OnPause();
            GuardarTemaParaElSplash();
        }

        /// <summary>
        /// Android pinta el splash antes de que corra la app. Desde Android 12 recuerda el tema que
        /// se le indique aquí; sin él, usa el del celular aunque en la app se haya elegido el otro.
        /// </summary>
        private void GuardarTemaParaElSplash()
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(31)) return;

            var modo = Microsoft.Maui.Controls.Application.Current?.UserAppTheme switch
            {
                AppTheme.Dark => UiNightMode.Yes,
                AppTheme.Light => UiNightMode.No,
                _ => UiNightMode.Auto, // sigue al celular
            };
            if (modo == _temaGuardado) return;

            _temaGuardado = modo;
            (GetSystemService(UiModeService) as UiModeManager)?.SetApplicationNightMode((int)modo);
        }

        private sealed class TemaOscuroDeLaApp : Java.Lang.Object, Kotlin.Jvm.Functions.IFunction1
        {
            public Java.Lang.Object Invoke(Java.Lang.Object? p0)
                => Java.Lang.Boolean.ValueOf(
                    Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark)!;
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            HandleIntent(intent, desdeOnCreate: false);
        }

        protected override void OnResume()
        {
            base.OnResume();
            if (_pendingWidgetNavigation)
            {
                _pendingWidgetNavigation = false;
                DeepLinkHandler.HandleWidgetCaptura();
            }
        }

        private void HandleIntent(Intent? intent, bool desdeOnCreate)
        {
            if (intent?.GetBooleanExtra(WidgetCaptura.ExtraWidgetCaptura, false) == true)
            {
                // Consumir el extra: si la Activity se recrea (p. ej. al cambiar
                // el idioma) OnCreate reutiliza este mismo Intent y volvería a dispararse.
                intent.RemoveExtra(WidgetCaptura.ExtraWidgetCaptura);

                // La re-entrega del intent del widget desde Recientes SOLO puede ocurrir en
                // OnCreate (recreación tras muerte del proceso); ahí el usuario solo quiere
                // abrir la app. Un intent que llega por OnNewIntent es siempre un tap
                // legítimo — algunos launchers marcan LaunchedFromHistory también en esos
                // taps, así que el filtro no debe aplicarse en esa ruta.
                bool redeliveryDesdeRecientes = desdeOnCreate &&
                    (intent.Flags & ActivityFlags.LaunchedFromHistory) != 0;

                if (!redeliveryDesdeRecientes)
                    _pendingWidgetNavigation = true;
                return;
            }

            if (intent?.Action == Intent.ActionView && intent.Data != null)
            {
                var uri = intent.Data.ToString();
                DeepLinkHandler.HandleDeepLink(uri);
                return;
            }

            if (intent?.Action == Intent.ActionSend && intent.Type?.StartsWith("image/") == true)
                HandleShareIntent(intent);
        }

        private void HandleShareIntent(Intent intent)
        {
#pragma warning disable CA1422
            var uri = intent.GetParcelableExtra(Intent.ExtraStream) as Android.Net.Uri;
#pragma warning restore CA1422
            if (uri == null) return;

            try
            {
                var fileName = $"shared_{DateTime.Now:yyyyMMddHHmmss}.jpg";
                var destPath = System.IO.Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, fileName);

                using var inputStream = ContentResolver!.OpenInputStream(uri);
                using var outputStream = System.IO.File.OpenWrite(destPath);
                inputStream!.CopyTo(outputStream);

                SharedImageHandler.HandleSharedImage(fileName);
            }
            catch (Exception ex)
            {
                App.Services?.GetService<IServicioLogs>()?.Log($"[SharedImage] Android: error copiando imagen — {ex.Message}");
            }
        }
    }
}
