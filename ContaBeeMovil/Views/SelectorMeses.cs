using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>Filtro de mes de una lista. Siempre tiene un mes elegido; al inicio, el actual.</summary>
public class SelectorMeses : SelectorFlotante
{
    private List<DateTime> _meses = [];

    public SelectorMeses()
    {
        Titulo = "Mes";
        Elegir(DateTime.Now);
    }

    public DateTime Mes => _meses[IndiceSeleccionado];

    // La lista se rehace cada vez: la app puede seguir abierta cuando cambia el mes.
    public void Elegir(DateTime mes)
    {
        _meses = MesesFiltro.Disponibles(DateTime.Now);
        Elementos = _meses.Select(MesesFiltro.Texto).ToList();
        IndiceSeleccionado = Math.Max(0, _meses.FindIndex(m => m.Year == mes.Year && m.Month == mes.Month));
    }
}
