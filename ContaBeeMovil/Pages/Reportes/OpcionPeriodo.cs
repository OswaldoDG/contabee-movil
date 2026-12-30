using CommunityToolkit.Mvvm.ComponentModel;

namespace ContaBeeMovil.Pages.Reportes;

/// <summary>Chip de año en el formulario de reporte.</summary>
public partial class OpcionAno(int ano) : ObservableObject
{
    public int Ano { get; } = ano;

    [ObservableProperty] private bool seleccionado;
}

/// <summary>Celda de la cuadrícula de meses. Los meses posteriores al actual salen apagados.</summary>
public partial class OpcionMes(int mes) : ObservableObject
{
    public int Mes { get; } = mes;
    public string Nombre { get; } = ReglasReporte.NombreMes(mes)[..3];

    // Posición en la cuadrícula de 4 columnas x 3 filas.
    public int Fila => (Mes - 1) / 4;
    public int Columna => (Mes - 1) % 4;

    [ObservableProperty] private bool habilitado;
    [ObservableProperty] private bool seleccionado;
}
