using System.Windows.Input;

namespace ContaBeeMovil.Views;

/// <summary>
/// Contenido de una lista sin elementos. <see cref="Texto"/> es el título, corto; la explicación va en
/// <see cref="Detalle"/>. El detalle y el botón solo aparecen si tienen texto.
/// </summary>
public partial class ListaVaciaView : ContentView
{
    public static readonly BindableProperty IconoProperty =
        BindableProperty.Create(nameof(Icono), typeof(string), typeof(ListaVaciaView), string.Empty);

    public static readonly BindableProperty TextoProperty =
        BindableProperty.Create(nameof(Texto), typeof(string), typeof(ListaVaciaView), string.Empty);

    public static readonly BindableProperty DetalleProperty =
        BindableProperty.Create(nameof(Detalle), typeof(string), typeof(ListaVaciaView),
            propertyChanged: (b, _, n) => ((ListaVaciaView)b).LabelDetalle.IsVisible = !string.IsNullOrEmpty((string?)n));

    public static readonly BindableProperty TextoBotonProperty =
        BindableProperty.Create(nameof(TextoBoton), typeof(string), typeof(ListaVaciaView),
            propertyChanged: (b, _, n) => ((ListaVaciaView)b).Boton.IsVisible = !string.IsNullOrEmpty((string?)n));

    public static readonly BindableProperty ComandoProperty =
        BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(ListaVaciaView));

    /// <summary>Ícono relleno (FluentUIFilled), el mismo con que el menú identifica la sección.</summary>
    public string Icono
    {
        get => (string)GetValue(IconoProperty);
        set => SetValue(IconoProperty, value);
    }

    public string Texto
    {
        get => (string)GetValue(TextoProperty);
        set => SetValue(TextoProperty, value);
    }

    public string? Detalle
    {
        get => (string?)GetValue(DetalleProperty);
        set => SetValue(DetalleProperty, value);
    }

    public string? TextoBoton
    {
        get => (string?)GetValue(TextoBotonProperty);
        set => SetValue(TextoBotonProperty, value);
    }

    public ICommand? Comando
    {
        get => (ICommand?)GetValue(ComandoProperty);
        set => SetValue(ComandoProperty, value);
    }

    public ListaVaciaView() => InitializeComponent();
}
