using System.Collections;
using System.Windows.Input;
using ContaBeeMovil.Helpers;
using Microsoft.Maui.Controls.Shapes;

namespace ContaBeeMovil.Views;

public partial class SelectorFlotante : ContentView
{
    public static readonly BindableProperty TituloProperty =
        BindableProperty.Create(nameof(Titulo), typeof(string), typeof(SelectorFlotante),
            defaultValue: string.Empty, propertyChanged: OnAparienciaChanged);

    public static readonly BindableProperty ElementosProperty =
        BindableProperty.Create(nameof(Elementos), typeof(IList), typeof(SelectorFlotante),
            defaultValue: null, propertyChanged: OnAparienciaChanged);

    public static readonly BindableProperty IndiceSeleccionadoProperty =
        BindableProperty.Create(nameof(IndiceSeleccionado), typeof(int), typeof(SelectorFlotante),
            defaultValue: -1, defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnSeleccionChanged);

    public static readonly BindableProperty ElementoSeleccionadoProperty =
        BindableProperty.Create(nameof(ElementoSeleccionado), typeof(object), typeof(SelectorFlotante),
            defaultValue: null, defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnElementoSeleccionadoChanged);

    public static readonly BindableProperty SeleccionCambiadaCommandProperty =
        BindableProperty.Create(nameof(SeleccionCambiadaCommand), typeof(ICommand), typeof(SelectorFlotante));

    public static readonly BindableProperty MaxAltoListaProperty =
        BindableProperty.Create(nameof(MaxAltoLista), typeof(double), typeof(SelectorFlotante), defaultValue: 300.0);

    public static readonly BindableProperty IndicePlaceholderProperty =
        BindableProperty.Create(nameof(IndicePlaceholder), typeof(int), typeof(SelectorFlotante),
            defaultValue: -1, propertyChanged: OnAparienciaChanged);

    // Cuando es true, el popup de opciones ignora el ancho del trigger y se expande
    // al ancho de la página. Útil para dropdowns con textos largos (p.ej. Uso CFDI)
    // que de otro modo se envuelven en varios renglones.
    public static readonly BindableProperty AnchoDropdownExpandidoProperty =
        BindableProperty.Create(nameof(AnchoDropdownExpandido), typeof(bool), typeof(SelectorFlotante),
            defaultValue: false);

    // Forma de los filtros de una lista (estilo ChipFiltro): se pone oscuro si tiene un valor elegido.
    public static readonly BindableProperty ChipProperty =
        BindableProperty.Create(nameof(Chip), typeof(bool), typeof(SelectorFlotante),
            defaultValue: false, propertyChanged: OnFormaChanged);

    // Forma de un campo de texto (estilo SelectorCampo), para un formulario.
    public static readonly BindableProperty CampoProperty =
        BindableProperty.Create(nameof(Campo), typeof(bool), typeof(SelectorFlotante),
            defaultValue: false, propertyChanged: OnFormaChanged);

    // Un chip con ícono no muestra el texto ni la flecha (botón de ordenar).
    public static readonly BindableProperty IconoProperty =
        BindableProperty.Create(nameof(Icono), typeof(string), typeof(SelectorFlotante),
            defaultValue: null, propertyChanged: OnFormaChanged);

    public string Titulo
    {
        get => (string)GetValue(TituloProperty);
        set => SetValue(TituloProperty, value);
    }

    public IList? Elementos
    {
        get => (IList?)GetValue(ElementosProperty);
        set => SetValue(ElementosProperty, value);
    }

    public int IndiceSeleccionado
    {
        get => (int)GetValue(IndiceSeleccionadoProperty);
        set => SetValue(IndiceSeleccionadoProperty, value);
    }

    public object? ElementoSeleccionado
    {
        get => GetValue(ElementoSeleccionadoProperty);
        set => SetValue(ElementoSeleccionadoProperty, value);
    }

    public ICommand? SeleccionCambiadaCommand
    {
        get => (ICommand?)GetValue(SeleccionCambiadaCommandProperty);
        set => SetValue(SeleccionCambiadaCommandProperty, value);
    }

    public double MaxAltoLista
    {
        get => (double)GetValue(MaxAltoListaProperty);
        set => SetValue(MaxAltoListaProperty, value);
    }

    public int IndicePlaceholder
    {
        get => (int)GetValue(IndicePlaceholderProperty);
        set => SetValue(IndicePlaceholderProperty, value);
    }

    public bool AnchoDropdownExpandido
    {
        get => (bool)GetValue(AnchoDropdownExpandidoProperty);
        set => SetValue(AnchoDropdownExpandidoProperty, value);
    }

    public bool Chip
    {
        get => (bool)GetValue(ChipProperty);
        set => SetValue(ChipProperty, value);
    }

    public bool Campo
    {
        get => (bool)GetValue(CampoProperty);
        set => SetValue(CampoProperty, value);
    }

    public string? Icono
    {
        get => (string?)GetValue(IconoProperty);
        set => SetValue(IconoProperty, value);
    }

    // Índice tras el cual se dibuja una línea divisoria en el dropdown (-1 = ninguna).
    // Separa las opciones recientes del resto.
    public int SeparadorDespuesDe { get; set; } = -1;

    public event EventHandler<int>? IndiceCambiado;

    private bool _sincronizando;

    public SelectorFlotante()
    {
        InitializeComponent();
        ActualizarTexto();
    }

    private void OnTriggerTapped(object? sender, TappedEventArgs e)
    {
        if (OverlayFlotante.EstaVisible)
        {
            OverlayFlotante.Ocultar();
            return;
        }
        _ = MostrarDropdown();
    }

    private async Task MostrarDropdown()
    {
        var elementos = Elementos;
        if (elementos is null || elementos.Count == 0) return;

        var lista = new VerticalStackLayout { Spacing = 0 };

        for (int i = 0; i < elementos.Count; i++)
        {
            var indice = i;
            var texto = elementos[i]?.ToString() ?? string.Empty;
            bool seleccionado = i == IndiceSeleccionado;

            var itemGrid = new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                Padding = new Thickness(14, 12),
            };

            // Sobre el amarillo de la opción elegida, el texto es oscuro en los dos temas.
            var colorTexto = UIHelpers.GetColor(seleccionado ? "OnPrimary" : "PrimaryText");

            var etiqueta = new Label { Text = texto, TextColor = colorTexto, VerticalOptions = LayoutOptions.Center };
            etiqueta.SetDynamicResource(StyleProperty, seleccionado ? "Body2Strong" : "Body2");
            itemGrid.Add(etiqueta);

            if (seleccionado)
            {
                var marca = new Label
                {
                    Text = Fonts.FluentUIFilled.checkmark_20_filled,
                    FontFamily = Fonts.FluentUIFilled.FontFamily,
                    TextColor = colorTexto,
                };
                marca.SetDynamicResource(StyleProperty, "Icono20");
                itemGrid.Add(marca, 1);
            }

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => SeleccionarIndice(indice);
            itemGrid.GestureRecognizers.Add(tap);

            lista.Add(seleccionado
                ? new Border
                {
                    BackgroundColor = UIHelpers.GetColor("Primary"),
                    Padding = 0,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    Content = itemGrid,
                }
                : itemGrid);

            if (i == SeparadorDespuesDe && i < elementos.Count - 1)
            {
                var separador = new BoxView();
                separador.SetDynamicResource(StyleProperty, "Divider");
                lista.Add(separador);
            }
        }

        const double altoItem = 44;
        double altoEstimado = elementos.Count * altoItem;
        View contenido;

        if (altoEstimado > MaxAltoLista)
        {
            contenido = new ScrollView
            {
                Content = lista,
                HeightRequest = MaxAltoLista,
            };
        }
        else
        {
            contenido = lista;
        }

        await OverlayFlotante.MostrarEnPagina(Trigger, contenido, Math.Max(Trigger.Width, Chip ? 200 : 150), AnchoDropdownExpandido);
    }

    private void SeleccionarIndice(int indice)
    {
        _sincronizando = true;
        try
        {
            IndiceSeleccionado = indice;
            if (Elementos is not null && indice >= 0 && indice < Elementos.Count)
                ElementoSeleccionado = Elementos[indice];
        }
        finally
        {
            _sincronizando = false;
        }

        OverlayFlotante.Ocultar();
        ActualizarTexto();
        IndiceCambiado?.Invoke(this, indice);
        SeleccionCambiadaCommand?.Execute(ElementoSeleccionado);
    }

    private void ActualizarTexto()
    {
        var elementos = Elementos;
        var indice = IndiceSeleccionado;

        bool conValor = elementos is not null && indice >= 0 && indice < elementos.Count && indice != IndicePlaceholder;
        LabelTexto.Text = conValor ? elementos![indice]?.ToString() ?? string.Empty : Titulo;

        if (!Chip)
        {
            UIHelpers.AsignarColor(LabelTexto, Label.TextColorProperty, conValor ? "PrimaryText" : "SecondaryText");
            return;
        }

        bool encendido = conValor && Icono is null;
        UIHelpers.EncenderFiltro(Trigger, LabelTexto, encendido);
        UIHelpers.AsignarColor(Flecha, Label.TextColorProperty,
            encendido ? "Background" : Icono is null ? "SecondaryText" : "PrimaryText");
    }

    private void AplicarForma()
    {
        if (Campo)
        {
            UIHelpers.AsignarEstilo(Trigger, "SelectorCampoFondo");
            UIHelpers.AsignarEstilo(LabelTexto, "Body1");
        }

        if (!Chip) return;

        bool soloIcono = Icono is not null;
        UIHelpers.AsignarEstilo(Trigger, soloIcono ? "BotonFiltroFondo" : "ChipFiltroFondo");
        UIHelpers.AsignarEstilo(LabelTexto, "Caption1");
        UIHelpers.AsignarEstilo(Flecha, soloIcono ? "Icono20" : "Icono16");
        LabelTexto.IsVisible = !soloIcono;
        LabelTexto.MaximumWidthRequest = 160; // un nombre largo no debe llenar toda la fila
        Flecha.Text = Icono ?? Fonts.FluentUI.chevron_down_16_regular;
        Flecha.HorizontalOptions = LayoutOptions.Center;
        Grid.SetColumn(Flecha, soloIcono ? 0 : 1);
        Grid.SetColumnSpan(Flecha, soloIcono ? 2 : 1);
        ActualizarTexto();
    }

    private static void OnFormaChanged(BindableObject bindable, object oldValue, object newValue)
        => ((SelectorFlotante)bindable).AplicarForma();

    private static void OnAparienciaChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is SelectorFlotante selector)
            selector.ActualizarTexto();
    }

    private static void OnSeleccionChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is SelectorFlotante selector && !selector._sincronizando)
        {
            var indice = (int)newValue;
            if (selector.Elementos is not null && indice >= 0 && indice < selector.Elementos.Count)
                selector.ElementoSeleccionado = selector.Elementos[indice];
            selector.ActualizarTexto();
        }
    }

    private static void OnElementoSeleccionadoChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is SelectorFlotante selector && !selector._sincronizando && selector.Elementos is not null)
        {
            for (int i = 0; i < selector.Elementos.Count; i++)
            {
                if (Equals(selector.Elementos[i], newValue))
                {
                    selector._sincronizando = true;
                    selector.IndiceSeleccionado = i;
                    selector._sincronizando = false;
                    break;
                }
            }
            selector.ActualizarTexto();
        }
    }
}
