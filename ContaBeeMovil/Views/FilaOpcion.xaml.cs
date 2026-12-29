using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>
/// Fila de menú: ícono relleno, título y, si hacen falta, un detalle y un control a la derecha.
/// Va dentro de una tarjeta con el estilo GrupoFilas, junto con las demás de su sección.
/// La flecha aparece sola en las filas que se tocan y no traen <see cref="Extra"/>.
/// </summary>
public partial class FilaOpcion : Grid
{
    private EventHandler<TappedEventArgs>? _tapped;
    private bool _secundaria;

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
            foreach (var etiqueta in new[] { LblIcono, LblTitulo, Flecha })
                UIHelpers.AsignarColor(etiqueta, Label.TextColorProperty, "Error");
        }
    }

    /// <summary>Opción poco usada: más chica, en gris, sin flecha y sin tarjeta. Va en un VerticalStackLayout sin estilo.</summary>
    public bool Secundaria
    {
        get => _secundaria;
        set
        {
            _secundaria = value;
            if (!value) return;
            Padding = new Thickness(16, 8);
            MinimumHeightRequest = 44;
            UIHelpers.AsignarColor(this, BackgroundColorProperty, "Background");
            UIHelpers.AsignarEstilo(LblTitulo, "Body2");
            foreach (var etiqueta in new[] { LblIcono, LblTitulo })
                UIHelpers.AsignarColor(etiqueta, Label.TextColorProperty, "SecondaryText");
            ActualizarFlecha();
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

    private void ActualizarFlecha() => Flecha.IsVisible = _tapped is not null && Extra is null && !_secundaria;
}
