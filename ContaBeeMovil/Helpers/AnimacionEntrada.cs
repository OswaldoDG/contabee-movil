using ContaBeeMovil.Services.Dev;
#if ANDROID
using Android.Views;
using Android.Views.Animations;
using Android.Widget;
using AView = Android.Views.View;
using Recursos = ContaBee.Resource;
#elif IOS
using CoreGraphics;
using UIKit;
#endif

namespace ContaBeeMovil.Helpers;

/// <summary>
/// Continúa el splash del sistema: una capa nativa idéntica a él tapa la app desde el primer
/// cuadro y, cuando la primera pantalla está lista, el logo viaja a su lugar (login) o se
/// desvanece (las demás). Solo corre una vez por arranque de la app.
/// </summary>
internal static class AnimacionEntrada
{
    /// <summary>Igual al de los maui_splash.xml de Android y al de LaunchScreen.storyboard de iOS.</summary>
    private const int TamanoLogo = 180;
    private const int DuracionMs = 550;
    private const int RetrasoFondoMs = 150;

    // En Windows no hay splash que continuar: nace preparada y sin capa.
    private static bool _preparada = OperatingSystem.IsWindows();
    private static bool _terminando;

    // MAUI muestra la primera pantalla antes de que exista la capa: su aviso se guarda aquí.
    private static bool _pantallaAvisada;
    private static Image? _destinoAvisado;

    private static readonly TaskCompletionSource _terminada = new();

    /// <summary>
    /// Descubre la pantalla. Con <paramref name="destino"/>, el logo termina exactamente sobre esa
    /// imagen. Sin capa pendiente no hace nada, así que se puede llamar en cada OnAppearing.
    /// La tarea acaba cuando la pantalla ya quedó descubierta.
    /// </summary>
    public static async Task TerminarAsync(Image? destino = null)
    {
        if (!_preparada)
        {
            _pantallaAvisada = true;
            _destinoAvisado = destino;
        }

        if (!_preparada || _terminando)
        {
            await _terminada.Task;
            return;
        }

        if (!HayCapa) return;
        _terminando = true;

        try
        {
            if (destino is not null)
                destino.Opacity = 0;

            await EsperarPantallaListaAsync(destino);
            // El tope cubre una animación que el sistema cancele (p. ej. la app pasa a segundo plano).
            await Task.WhenAny(AnimarAsync(destino), Task.Delay(3000));
        }
        catch (Exception ex)
        {
            App.Services.GetRequiredService<IServicioLogs>().Error($"[Entrada] {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            if (destino is not null)
                destino.Opacity = 1;
            QuitarCapa();
            _terminada.TrySetResult();
        }
    }

    private static async Task EsperarPantallaListaAsync(Image? destino)
    {
#if ANDROID
        // El splash del sistema se retira después del primer cuadro; antes de él no hay nada que esperar.
        await Task.WhenAny(_primerCuadro.Task, Task.Delay(3000));
        await Task.WhenAny(_splashRetirado.Task, Task.Delay(500));
#endif
        for (var i = 0; i < 20 && destino is { Width: <= 0 }; i++)
            await Task.Delay(50);

        // Deja pasar el primer acomodo de la pantalla para que no trabe la animación.
        await Task.Delay(200);
    }

    /// <summary>
    /// Atiende el aviso que llegó antes que la capa. Si ninguna pantalla avisa (error al arrancar),
    /// la quita a los 6 segundos para no dejar la app tapada.
    /// </summary>
    private static async void ProgramarFinal()
    {
        if (!_pantallaAvisada)
            await Task.Delay(6000);

        var destino = _destinoAvisado;
        _destinoAvisado = null;
        await TerminarAsync(destino);
    }

#if ANDROID
    private static readonly TaskCompletionSource _primerCuadro = new();
    private static readonly TaskCompletionSource _splashRetirado = new();
    private static FrameLayout? _capa;
    private static AView? _fondo;
    private static ImageView? _logo;

    private static bool HayCapa => _capa is not null;

    public static void Preparar(Android.App.Activity actividad)
    {
        if (_preparada) return;
        _preparada = true;

        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            actividad.SplashScreen!.SetOnExitAnimationListener(new RetirarSplash());
        else
            _splashRetirado.TrySetResult();

        var lado = (int)(TamanoLogo * actividad.Resources!.DisplayMetrics!.Density);

        _fondo = new AView(actividad);
        // Contexto de la aplicación: tiene el mismo modo, claro u oscuro, con el que Android pintó el splash.
        _fondo.SetBackgroundColor(new Android.Graphics.Color(AndroidX.Core.Content.ContextCompat.GetColor(
            Android.App.Application.Context, Recursos.Color.maui_splash_color)));
        _logo = new ImageView(actividad);
        _logo.SetImageResource(Recursos.Drawable.contabee);

        _capa = new FrameLayout(actividad)
        {
            Clickable = true, // no deja pasar toques a la pantalla que aún no se ve
            ImportantForAccessibility = ImportantForAccessibility.NoHideDescendants,
        };
        _capa.AddView(_fondo, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        _capa.AddView(_logo, new FrameLayout.LayoutParams(lado, lado, GravityFlags.Center));

        ((ViewGroup)actividad.Window!.DecorView).AddView(_capa,
            new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        _capa.Post(() => _primerCuadro.TrySetResult());

        ProgramarFinal();
    }

    // Con las animaciones desactivadas en el celular, Android salta directo al final.
    private static Task AnimarAsync(Image? destino)
    {
        var fin = new TaskCompletionSource();
        var animacion = _logo!.Animate()!
            .SetDuration(DuracionMs)!
            .SetInterpolator(new PathInterpolator(0.3f, 0f, 0.1f, 1f))!
            .WithEndAction(new Java.Lang.Runnable(() => fin.TrySetResult()))!;

        if (destino?.Handler?.PlatformView is AView vista && vista.Width > 0)
        {
            int[] desde = new int[2], hasta = new int[2];
            _logo.GetLocationInWindow(desde);
            vista.GetLocationInWindow(hasta);
            var escala = (float)vista.Width / _logo.Width;

            animacion.TranslationX(hasta[0] + vista.Width / 2f - desde[0] - _logo.Width / 2f)!
                .TranslationY(hasta[1] + vista.Height / 2f - desde[1] - _logo.Height / 2f)!
                .ScaleX(escala)!.ScaleY(escala);
        }
        else
        {
            animacion.ScaleX(1.3f)!.ScaleY(1.3f)!.Alpha(0);
        }

        _fondo!.Animate()!.Alpha(0)!.SetStartDelay(RetrasoFondoMs)!.SetDuration(DuracionMs - RetrasoFondoMs)!.Start();
        animacion.Start();
        return fin.Task;
    }

    private static void QuitarCapa()
    {
        (_capa?.Parent as ViewGroup)?.RemoveView(_capa);
        _capa = null;
        _fondo = null;
        _logo = null;
    }

    /// <summary>Quita el splash sin la animación del sistema, que movería el logo antes que la nuestra.</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("android31.0")]
    private sealed class RetirarSplash : Java.Lang.Object, Android.Window.ISplashScreenOnExitAnimationListener
    {
        public void OnSplashScreenExit(Android.Window.SplashScreenView view)
        {
            view.Remove();
            _splashRetirado.TrySetResult();
        }
    }
#elif IOS
    private static UIWindow? _ventana;
    private static UIView? _capa;
    private static UIImageView? _logo;
    private static UIColor? _color;

    private static bool HayCapa => _capa is not null;

    public static void Preparar(UIWindow? ventana)
    {
        if (_preparada || ventana is null) return;
        _preparada = true;

        _ventana = ventana;
        // Se resuelve con el modo del iPhone, como el splash, y no con el elegido en la app.
        _color = UIColor.SystemBackground.GetResolvedColor(ventana.Screen.TraitCollection);
        _capa = new UIView(ventana.Bounds)
        {
            BackgroundColor = _color,
            AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight,
            AccessibilityElementsHidden = true,
        };
        _logo = new UIImageView(new CGRect(0, 0, TamanoLogo, TamanoLogo))
        {
            Image = UIImage.FromBundle("contabee"),
            ContentMode = UIViewContentMode.ScaleAspectFit,
            Center = new CGPoint(_capa.Bounds.GetMidX(), _capa.Bounds.GetMidY()),
            AutoresizingMask = UIViewAutoresizing.FlexibleMargins,
        };
        _capa.AddSubview(_logo);
        ventana.AddSubview(_capa);

        ProgramarFinal();
    }

    private static Task AnimarAsync(Image? destino)
    {
        var fin = new TaskCompletionSource();
        var logo = _logo!;
        var capa = _capa!;
        _ventana!.BringSubviewToFront(capa);

        CGRect? marco = destino?.Handler?.PlatformView is UIView vista && vista.Bounds.Width > 0
            ? vista.ConvertRectToView(vista.Bounds, capa)
            : null;

        UIView.Animate(DuracionMs / 1000d, 0, UIViewAnimationOptions.CurveEaseInOut, () =>
        {
            if (UIAccessibility.IsReduceMotionEnabled)
            {
                logo.Alpha = 0;
            }
            else if (marco is { } m)
            {
                logo.Center = new CGPoint(m.GetMidX(), m.GetMidY());
                logo.Transform = CGAffineTransform.MakeScale(m.Width / TamanoLogo, m.Height / TamanoLogo);
            }
            else
            {
                logo.Transform = CGAffineTransform.MakeScale(1.3f, 1.3f);
                logo.Alpha = 0;
            }
        }, () => fin.TrySetResult());

        UIView.Animate((DuracionMs - RetrasoFondoMs) / 1000d, RetrasoFondoMs / 1000d, UIViewAnimationOptions.CurveEaseInOut,
            () => capa.BackgroundColor = _color!.ColorWithAlpha(0), () => { });

        return fin.Task;
    }

    private static void QuitarCapa()
    {
        _capa?.RemoveFromSuperview();
        _capa = null;
        _logo = null;
        _ventana = null;
    }
#else
    private static bool HayCapa => false;
    private static Task AnimarAsync(Image? destino) => Task.CompletedTask;
    private static void QuitarCapa() { }
#endif
}
