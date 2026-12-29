using ContaBeeMovil.Helpers;
namespace ContaBeeMovil.Controls;

public partial class SimpleTabBar : ContentView
{
    public event EventHandler<int>? TabChanged;

    public static readonly BindableProperty SelectedIndexProperty =
        BindableProperty.Create(
            nameof(SelectedIndex),
            typeof(int),
            typeof(SimpleTabBar),
            defaultValue: 0,
            propertyChanged: (b, _, n) => ((SimpleTabBar)b).UpdateVisualState((int)n));

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    // Según el largo del nombre: con columnas iguales, "Comprobaciones" se corta. Iguales a las del XAML.
    private static readonly double[] Anchos = [0.8, 1, 1, 1.35, 0.8];

    public SimpleTabBar()
    {
        InitializeComponent();
        UpdateVisualState(0);
    }

    private void OnTabInicio_Tapped(object? sender, TappedEventArgs e)        => SelectTab(0);
    private void OnTabFacturacion_Tapped(object? sender, TappedEventArgs e)   => SelectTab(1);
    private void OnTabDevoluciones_Tapped(object? sender, TappedEventArgs e)  => SelectTab(2);
    private void OnTabComprobaciones_Tapped(object? sender, TappedEventArgs e) => SelectTab(3);
    private void OnTabEquipo_Tapped(object? sender, TappedEventArgs e)        => SelectTab(4);

    private void SelectTab(int index)
    {
        if (SelectedIndex == index) return;
        SelectedIndex = index;
        TabChanged?.Invoke(this, index);
    }

    /// <summary>Muestra u oculta una pestaña; oculta, su columna mide 0 y las demás se reparten el ancho.</summary>
    public void SetTabVisible(int index, bool visible)
    {
        View[] tabs = [TabInicio, TabFacturacion, TabDevoluciones, TabComprobaciones, TabEquipo];
        tabs[index].IsVisible = visible;
        TabsGrid.ColumnDefinitions[index].Width = visible ? new GridLength(Anchos[index], GridUnitType.Star) : new GridLength(0);
    }

    private void UpdateVisualState(int index)
    {
        Border[] capsulas = [CapsulaInicio, CapsulaFacturacion, CapsulaDevoluciones, CapsulaComprobaciones, CapsulaEquipo];
        Label[] iconos = [IconInicio, IconFacturacion, IconDevoluciones, IconComprobaciones, IconEquipo];
        Label[] textos = [LblInicio, LblFacturacion, LblDevoluciones, LblComprobaciones, LblEquipo];

        for (var i = 0; i < capsulas.Length; i++)
        {
            var actual = i == index;
            capsulas[i].IsVisible = actual;
            textos[i].FontAttributes = actual ? FontAttributes.Bold : FontAttributes.None;
            UIHelpers.AsignarColor(iconos[i], Label.TextColorProperty, actual ? "OnPrimary" : "SecondaryText");
            UIHelpers.AsignarColor(textos[i], Label.TextColorProperty, actual ? "PrimaryText" : "SecondaryText");
        }
    }
}
