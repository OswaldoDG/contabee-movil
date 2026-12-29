namespace ContaBeeMovil.Views;

/// <summary>
/// Casilla amarilla con palomita negra. Sustituye a CheckBox, donde la palomita es un hueco
/// que deja ver el fondo y se pierde en modo claro.
/// </summary>
public partial class Casilla : ContentView
{
    public static readonly BindableProperty IsCheckedProperty =
        BindableProperty.Create(nameof(IsChecked), typeof(bool), typeof(Casilla), false, BindingMode.TwoWay,
            propertyChanged: (b, _, n) => ((Casilla)b).AlCambiar((bool)n));

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public event EventHandler<CheckedChangedEventArgs>? CheckedChanged;

    public Casilla()
    {
        InitializeComponent();
        Pintar();
    }

    private void OnTocada(object? sender, TappedEventArgs e)
    {
        if (IsEnabled) IsChecked = !IsChecked;
    }

    private void AlCambiar(bool marcada)
    {
        Pintar();
        CheckedChanged?.Invoke(this, new CheckedChangedEventArgs(marcada));
    }

    private void Pintar()
    {
        Marca.IsVisible = IsChecked;
        SemanticProperties.SetHint(this, IsChecked ? "Casilla marcada" : "Casilla sin marcar");
    }
}
