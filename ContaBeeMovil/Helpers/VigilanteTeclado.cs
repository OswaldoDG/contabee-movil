#if ANDROID
using AndroidX.Core.View;
#endif

namespace ContaBeeMovil.Helpers;

/// <summary>
/// Avisa cuando el teclado se muestra o se oculta. En iOS basta con el foco de los campos; en
/// Android no, porque al cerrar el teclado con "atrás" el campo lo conserva.
/// </summary>
public sealed class VigilanteTeclado
#if ANDROID
    : Java.Lang.Object, Android.Views.ViewTreeObserver.IOnGlobalLayoutListener
#endif
{
    private readonly Action<bool> _alCambiar;
    private readonly Entry[] _campos;
    private bool _abierto;

    public VigilanteTeclado(Action<bool> alCambiar, params Entry[] campos)
    {
        _alCambiar = alCambiar;
        _campos = campos;
#if ANDROID
        _ventana?.ViewTreeObserver?.AddOnGlobalLayoutListener(this);
#else
        foreach (var campo in _campos)
        {
            campo.Focused += OnFoco;
            campo.Unfocused += OnFoco;
        }
#endif
    }

    public void Detener()
    {
#if ANDROID
        _ventana?.ViewTreeObserver?.RemoveOnGlobalLayoutListener(this);
#else
        foreach (var campo in _campos)
        {
            campo.Focused -= OnFoco;
            campo.Unfocused -= OnFoco;
        }
#endif
    }

#if ANDROID
    private readonly Android.Views.View? _ventana = Platform.CurrentActivity?.Window?.DecorView;

    public void OnGlobalLayout() => Avisar(_ventana is not null
        && ViewCompat.GetRootWindowInsets(_ventana)?.IsVisible(WindowInsetsCompat.Type.Ime()) == true);
#else
    private void OnFoco(object? sender, FocusEventArgs e) => Avisar(_campos.Any(c => c.IsFocused));
#endif

    private void Avisar(bool abierto)
    {
        if (abierto == _abierto) return;

        _abierto = abierto;
        _alCambiar(abierto);
    }
}
