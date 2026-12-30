using CommunityToolkit.Mvvm.ComponentModel;
using Contabee.Api.Transcript;

namespace ContaBeeMovil.Pages.Reportes;

/// <summary>Una solicitud de reporte tal como se pinta en la lista.</summary>
public partial class FilaReporte : ObservableObject
{
    public FilaReporte(SolicitudReporteResumen s, DateTime ahoraLocal)
    {
        Id = s.Id;
        Ano = s.Ano;
        Mes = s.Mes;
        Correos = s.Correos?.ToList() ?? [];
        Resultado = s.Resultado;
        Titulo = $"{ReglasReporte.NombreMes(s.Mes)} {s.Ano}";
        Subtitulo = $"pedido {ReglasReporte.FechaPedido(s.Fecha, ahoraLocal)}";
    }

    public long Id { get; }
    public int Ano { get; }
    public int Mes { get; }
    public List<string> Correos { get; }
    public ResultadoSolicitudReporte Resultado { get; }
    public string Titulo { get; }
    public string Subtitulo { get; }

    public bool EsEnCola => Resultado == ResultadoSolicitudReporte.EnCola;
    public bool EsGenerando => Resultado == ResultadoSolicitudReporte.Generando;
    public bool EsListo => Resultado == ResultadoSolicitudReporte.Listo;
    public bool EsSinFacturas => Resultado == ResultadoSolicitudReporte.SinFacturas;
    public bool EsError => Resultado == ResultadoSolicitudReporte.Error;
    public bool EstaPendiente => EsEnCola || EsGenerando;

    [ObservableProperty] private bool estaOcupada;
}
