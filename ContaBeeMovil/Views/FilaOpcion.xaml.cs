using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>
/// Fila de menú en tarjeta: ícono relleno, título y, si hacen falta, un detalle y un control a la derecha.
/// La flecha aparece sola en las filas que se tocan y no traen <see cref="Extra"/>.
/// </summary>
public partial class FilaOpcion : Border
{
    private EventHandler<TappedEventArgs>? _tapped;

    public FilaOpcion() => InitializeComponent();

    public string Icono
    {
        get => LblIcono.Text;
        set => LblIcono.Text = value;
    }

    public string Titulo
    {
        get => LblTitulo.Text;
        set => LblTitulo.Text = value;
    }

    public string? Detalle
    {
        get => LblDetalle.Text;
        set
        {
            LblDetalle.Text = value;
            LblDetalle.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    /// <summary>Lo que va a la derecha en lugar de la flecha: un interruptor, un estado.</summary>
    public View? Extra
    {
        get => Final.Content;
        set
        {
            Final.Content = value;
            ActualizarFlecha();
        }
    }

    /// <summary>Pinta la fila en rojo: la acción borra algo o no se puede deshacer.</summary>
    public bool Peligro
    {
        set
        {
            if (!value) return;
            UIHelpers.AsignarColor(FranjaFila, BoxView.ColorProperty, "Error");
            foreach (var etiqueta in new[] { LblIcono, LblTitulo, Flecha })
                UIHelpers.AsignarColor(etiqueta, Label.TextColorProperty, "Error");
        }
    }

    // El toque se agrega solo si alguien lo escucha: en una fila con interruptor le robaría el toque en iOS.
    public event EventHandler<TappedEventArgs> Tapped
    {
        add
        {
            if (_tapped is null)
            {
                var toque = new TapGestureRecognizer();
                toque.Tapped += (_, e) => _tapped?.Invoke(this, e);
                GestureRecognizers.Add(toque);
            }

            _tapped += value;
            ActualizarFlecha();
        }
        remove => _tapped -= value;
    }

    private void ActualizarFlecha() => Flecha.IsVisible = _tapped is not null && Extra is null;
}
