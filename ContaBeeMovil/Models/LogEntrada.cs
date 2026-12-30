using System.ComponentModel;
using System.Text.RegularExpressions;

namespace ContaBeeMovil.Models;

public class LogEntrada : INotifyPropertyChanged
{
    private static readonly Regex ConOrigen = new(@"^\[([^\]]+)\]\s*(.*)$", RegexOptions.Singleline);

    public LogEntrada(string nivel, string hora, string mensaje)
    {
        Nivel = nivel;
        Hora = hora;
        TextoCompleto = $"[{hora}] [{nivel}] {mensaje}";

        var partes = ConOrigen.Match(mensaje);
        Origen = partes.Success ? partes.Groups[1].Value : "General";
        Detalle = partes.Success ? partes.Groups[2].Value : mensaje;
    }

    /// <summary>INFO, WARN o ERROR.</summary>
    public string Nivel { get; }
    public string Hora { get; }

    /// <summary>Lo que va entre corchetes al inicio del mensaje: "[Login] ..." da "Login".</summary>
    public string Origen { get; }
    public string Detalle { get; }
    public string TextoCompleto { get; }

    private bool _abierta;

    /// <summary>Solo de la pantalla: muestra el mensaje entero y el botón de copiar.</summary>
    public bool Abierta
    {
        get => _abierta;
        set
        {
            if (_abierta == value) return;
            _abierta = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Abierta)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <param name="nivel">Null acepta todos.</param>
    public bool Coincide(string? nivel, string busqueda) =>
        (nivel is null || nivel == Nivel)
        && TextoCompleto.Contains(busqueda.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
