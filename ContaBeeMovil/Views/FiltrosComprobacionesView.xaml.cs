using System.Windows.Input;
using CommunityToolkit.Maui.Extensions;
using ContaBeeMovil.Helpers;
using Busqueda = Contabee.Api.Transcript.Busqueda;
using Filtro = Contabee.Api.Transcript.Filtro;
using Operador = Contabee.Api.Transcript.Operador;
using Paginado = Contabee.Api.Transcript.Paginado;

namespace ContaBeeMovil.Views;

public partial class FiltrosComprobacionesView : ContentView
{
    private static readonly List<string> _estados =
        ["Todos", "Abierta", "Cerrada", "Cancelada"];

    private static readonly List<string> _cumplimientos =
        ["Todos", "10 %", "20 %", "30 %", "40 %", "50 %", "60 %", "70 %", "80 %", "90 %", "100 %"];

    // Cada campo va seguido de sus dos sentidos: el índice es campo * 2 + (ascendente ? 1 : 0),
    // y los dos datos se guardan por separado, como antes de que fueran una sola lista.
    private static readonly List<string> _ordenes =
        ["Más recientes", "Más antiguas", "Vencen al final", "Vencen primero",
         "Monto mayor", "Monto menor", "Mayor porcentaje", "Menor porcentaje"];

    private static readonly string[] _camposOrden = ["Creacion", "Cierre", "Monto", "PorcentajeCompropbar"];

    // Se elige en la ventana "Más filtros"
    private int _cumplimiento;

    public static readonly BindableProperty BuscarCommandProperty =
        BindableProperty.Create(
            nameof(BuscarCommand),
            typeof(ICommand),
            typeof(FiltrosComprobacionesView));

    public ICommand? BuscarCommand
    {
        get => (ICommand?)GetValue(BuscarCommandProperty);
        set => SetValue(BuscarCommandProperty, value);
    }

    public FiltrosComprobacionesView()
    {
        InitializeComponent();

        SelectorEstado.Elementos = _estados;
        SelectorOrden.Elementos = _ordenes;
        RestaurarEstado();

        // Solo avisan cuando elige el usuario, no cuando se restaura lo guardado
        SelectorMes.IndiceCambiado          += (_, _) => EjecutarBusqueda();
        SelectorEstado.IndiceCambiado       += (_, _) => EjecutarBusqueda();
        SelectorDestinatario.IndiceCambiado += (_, _) => EjecutarBusqueda();
        SelectorOrden.IndiceCambiado        += (_, _) => EjecutarBusqueda();
    }

    /// <summary>Pone los filtros guardados de la cuenta fiscal actual, o ninguno si no hay.</summary>
    public void RestaurarEstado()
    {
        var estado = FiltrosGuardados.Leer<FiltrosPersistidos>(FiltrosGuardados.Comprobaciones);

        SelectorMes.Elegir(MesesFiltro.LeerGuardado(estado?.Anio, estado?.MesIndex ?? -1, DateTime.Now));
        SelectorEstado.IndiceSeleccionado = IndiceValido(estado?.EstadoIndex, _estados.Count);
        SelectorDestinatario.Restaurar(estado?.DestinatarioIndex ?? 0);
        SelectorOrden.IndiceSeleccionado =
            IndiceValido(estado?.OrdenIndex * 2 + (estado?.OrdenAscendente == true ? 1 : 0), _ordenes.Count);
        _cumplimiento = IndiceValido(estado?.CumplimientoIndex, _cumplimientos.Count);
        ActualizarBotonFiltros();
    }

    private static int IndiceValido(int? indice, int cantidad) => indice >= 0 && indice < cantidad ? indice.Value : 0;

    private void GuardarEstado() =>
        FiltrosGuardados.Guardar(FiltrosGuardados.Comprobaciones, new FiltrosPersistidos(
            SelectorMes.Mes.Year.ToString(),
            SelectorMes.Mes.Month - 1,
            SelectorEstado.IndiceSeleccionado,
            SelectorDestinatario.IndiceSeleccionado,
            _cumplimiento,
            SelectorOrden.IndiceSeleccionado / 2,
            SelectorOrden.IndiceSeleccionado % 2 == 1));

    public Busqueda BusquedaActual
    {
        get
        {
            var filtros = new List<Filtro>();

            if (SelectorDestinatario.CuentaFiscalId is Guid cuentaFiscalId)
                filtros.Add(new Filtro { Propiedad = "CuentaFiscalId", Operador = Operador.Igual, Valores = [cuentaFiscalId.ToString()] });

            var (inicio, fin) = RangosFecha.RangoUtcDelMes(SelectorMes.Mes.Year, SelectorMes.Mes.Month);
            filtros.Add(new Filtro { Propiedad = "Creacion", Operador = Operador.Entre, Valores = [inicio, fin] });

            // "Todos" = sin filtro de Estado: el back solo evalúa Valores[0] en filtros de enum.
            if (SelectorEstado.IndiceSeleccionado > 0)
                filtros.Add(new Filtro { Propiedad = "Estado", Operador = Operador.Igual, Valores = [_estados[SelectorEstado.IndiceSeleccionado]] });

            // Cada opción vale 10 más que la anterior
            if (_cumplimiento > 0)
                filtros.Add(new Filtro { Propiedad = "PorcentajeCompropbar", Operador = Operador.Igual, Valores = [(_cumplimiento * 10).ToString()] });

            return new Busqueda
            {
                Filtros = filtros,
                OrdernarDesc = SelectorOrden.IndiceSeleccionado % 2 == 0,
                OrdenarPropiedad = _camposOrden[SelectorOrden.IndiceSeleccionado / 2],
                Paginado = new Paginado { Pagina = 1, TamanoPagina = 10 },
                Contar = true
            };
        }
    }

    public void SeleccionarPeriodoActual()
    {
        SelectorMes.Elegir(DateTime.Now);
        GuardarEstado();
    }

    private void EjecutarBusqueda()
    {
        GuardarEstado();
        var busqueda = BusquedaActual;
        if (BuscarCommand?.CanExecute(busqueda) == true)
            BuscarCommand.Execute(busqueda);
    }

    private async void OnAbrirFiltros(object sender, TappedEventArgs e)
    {
        var ventana = new FiltrosPopup(
            alBuscar: (cumplimiento, _, _) =>
            {
                _cumplimiento = cumplimiento;
                ActualizarBotonFiltros();
                EjecutarBusqueda();
            },
            alLimpiar: Limpiar,
            uno: new("Cumplimiento", _cumplimientos, _cumplimiento));
        await Shell.Current.ShowPopupAsync(ventana);
    }

    private void Limpiar()
    {
        SelectorMes.Elegir(DateTime.Now);
        SelectorEstado.IndiceSeleccionado = 0;
        SelectorDestinatario.IndiceSeleccionado = 0;
        _cumplimiento = 0;
        ActualizarBotonFiltros();
        EjecutarBusqueda();
    }

    // Se ve como un chip con valor si algo de la ventana está filtrando
    private void ActualizarBotonFiltros() =>
        UIHelpers.EncenderFiltro(FondoFiltros, IconoFiltros, _cumplimiento > 0);

    private record FiltrosPersistidos(
        string? Anio,
        int MesIndex,
        int EstadoIndex,
        int DestinatarioIndex,
        int CumplimientoIndex,
        int OrdenIndex,
        bool OrdenAscendente
    );
}
