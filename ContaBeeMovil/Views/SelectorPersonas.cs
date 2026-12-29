using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Device;

namespace ContaBeeMovil.Views;

/// <summary>Filtro de una lista por persona del equipo (creador o destinatario). La primera opción es "Todos".</summary>
public class SelectorPersonas : SelectorFlotante
{
    // La cuenta fiscal de cada opción: la búsqueda filtra por ella, no por la persona
    private readonly List<string> _cuentas = [];
    private string? _emailSesion;

    public SelectorPersonas()
    {
        IndicePlaceholder = 0;
        Cargar();

        AppState.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppState.MisUsuarios) or nameof(AppState.CuentaFiscalActual))
                Cargar();
        };

        Loaded += async (_, _) =>
        {
            if (_emailSesion == null && !AppState.Instance.EsLoginLess)
            {
                var sesion = IPlatformApplication.Current?.Services.GetService<IServicioSesion>();
                _emailSesion = await sesion!.LeeEmailAsync();
            }
            Cargar();
        };
    }

    /// <summary>La cuenta de la persona elegida; con "Todos", la cuenta fiscal actual.</summary>
    public Guid? CuentaFiscalId =>
        Guid.TryParse(_cuentas.ElementAtOrDefault(IndiceSeleccionado), out var id)
            ? id
            : AppState.Instance.CuentaFiscalActual?.CuentaFiscalId;

    /// <summary>Elige la opción guardada en el celular, o "Todos" si ya no existe.</summary>
    public void Restaurar(int indice)
    {
        Cargar();
        IndiceSeleccionado = indice >= 0 && indice < _cuentas.Count ? indice : 0;
    }

    private void Cargar()
    {
        var usuarios = AppState.Instance.MisUsuarios ?? [];
        var cuentaFiscalActual = AppState.Instance.CuentaFiscalActual;
        var cuentaFiscalActualId = cuentaFiscalActual?.CuentaFiscalId;
        var usuarioSesionId = _emailSesion != null
            ? usuarios.FirstOrDefault(u => string.Equals(u.Email, _emailSesion, StringComparison.OrdinalIgnoreCase))?.Id
            : null;

        // El chip está a la vista: si la lista se recarga, no debe perder a quien se eligió.
        var elegida = _cuentas.ElementAtOrDefault(IndiceSeleccionado);

        _cuentas.Clear();
        _cuentas.Add(string.Empty);
        var etiquetas = new List<string> { "Todos" };

        bool esLoginLessSecundario = AppState.Instance.EsLoginLess
            && cuentaFiscalActual?.TipoCuenta == Contabee.Api.Crm.TipoCuenta.Secundaria;

        var usuariosFiltrados = esLoginLessSecundario
            ? usuarios.Where(u => u.Id == cuentaFiscalActual!.UsuarioId)
            : usuarios.Where(u => u.TipoCuenta != Contabee.Api.Identidad.TipoCuentaUsuario.UsuarioCaptura
                                  && u.AsociacionActiva);

        foreach (var u in usuariosFiltrados)
        {
            var nombre = u.Nombre ?? u.UserName ?? u.Email ?? u.Id.ToString();
            if (nombre.Contains('@'))
                nombre = nombre[..nombre.IndexOf('@')];

            var etiqueta = (u.Id == usuarioSesionId || esLoginLessSecundario)
                ? $"{nombre} (Yo)"
                : $"{nombre} ({ObtenerEtiquetaTipo(u.TipoCuenta)})";

            etiquetas.Add(etiqueta);
            _cuentas.Add(u.CuentaFiscalId?.ToString() ?? cuentaFiscalActualId?.ToString() ?? string.Empty);
        }

        Elementos = etiquetas;
        IndiceSeleccionado = Math.Max(0, _cuentas.IndexOf(elegida ?? string.Empty));
    }

    private static string ObtenerEtiquetaTipo(Contabee.Api.Identidad.TipoCuentaUsuario tipoCuenta) => tipoCuenta switch
    {
        Contabee.Api.Identidad.TipoCuentaUsuario.Empleado         => "Empleado",
        Contabee.Api.Identidad.TipoCuentaUsuario.EmpleadoCliente  => "Empleado / Cliente",
        Contabee.Api.Identidad.TipoCuentaUsuario.LoginLessCliente => "Sin contraseña",
        _                                                          => "Colaborador"
    };
}
