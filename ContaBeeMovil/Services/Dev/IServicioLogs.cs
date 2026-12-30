namespace ContaBeeMovil.Services.Dev;

public interface IServicioLogs
{
    void Log(string mensaje);
    void Info(string mensaje);
    void Warn(string mensaje);
    void Error(string mensaje);

    /// <summary>Vacía la lista de la pantalla; el archivo del día se conserva.</summary>
    void Limpiar();

    /// <summary>Ruta del archivo con los registros de hoy. Puede no existir todavía.</summary>
    string ArchivoDelDia { get; }
}
