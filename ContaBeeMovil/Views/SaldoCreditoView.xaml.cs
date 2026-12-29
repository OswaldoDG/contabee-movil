using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>Créditos disponibles de un tipo. Muestra "—" mientras no se le da una cantidad.</summary>
public partial class SaldoCreditoView : VerticalStackLayout
{
    public SaldoCreditoView() => InitializeComponent();

    public string Tipo
    {
        get => LblTipo.Text;
        set => LblTipo.Text = value;
    }

    /// <summary>Clave del color en Colors.xaml: Captura, ColabMarca o AutoMarca.</summary>
    public string ClaveColor
    {
        set => UIHelpers.AsignarColor(Marca, BoxView.ColorProperty, value);
    }

    public int Cantidad
    {
        set => LblCantidad.Text = value.ToString();
    }
}
