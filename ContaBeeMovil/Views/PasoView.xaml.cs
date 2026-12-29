namespace ContaBeeMovil.Views;

/// <summary>Paso numerado de una lista de instrucciones.</summary>
public partial class PasoView : ContentView
{
    public static readonly BindableProperty NumeroProperty =
        BindableProperty.Create(nameof(Numero), typeof(string), typeof(PasoView), string.Empty);

    public static readonly BindableProperty TextoProperty =
        BindableProperty.Create(nameof(Texto), typeof(string), typeof(PasoView), string.Empty);

    public string Numero
    {
        get => (string)GetValue(NumeroProperty);
        set => SetValue(NumeroProperty, value);
    }

    public string Texto
    {
        get => (string)GetValue(TextoProperty);
        set => SetValue(TextoProperty, value);
    }

    public PasoView() => InitializeComponent();
}
