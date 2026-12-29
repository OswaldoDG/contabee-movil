namespace ContaBeeMovil.Helpers;

/// <summary>Meses que se pueden elegir en los filtros de las listas.</summary>
public static class MesesFiltro
{
    private static readonly string[] _nombres =
        ["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"];

    /// <summary>Del mes actual hacia atrás, hasta enero del año pasado.</summary>
    public static List<DateTime> Disponibles(DateTime hoy)
    {
        var actual = new DateTime(hoy.Year, hoy.Month, 1);
        return Enumerable.Range(0, 12 + hoy.Month).Select(i => actual.AddMonths(-i)).ToList();
    }

    public static string Texto(DateTime mes) => $"{_nombres[mes.Month - 1]} {mes.Year}";

    /// <summary>
    /// Mes de un filtro guardado en el celular, con el año en texto y el mes contado desde cero.
    /// Si ya no está en la lista, da el mes actual.
    /// </summary>
    public static DateTime LeerGuardado(string? anio, int mesDesdeCero, DateTime hoy)
    {
        var meses = Disponibles(hoy);
        return meses.FirstOrDefault(m => m.Year.ToString() == anio && m.Month == mesDesdeCero + 1, meses[0]);
    }
}
