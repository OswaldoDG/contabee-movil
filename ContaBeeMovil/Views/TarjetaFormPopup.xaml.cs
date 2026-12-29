using CommunityToolkit.Maui.Views;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Models;

namespace ContaBeeMovil.Views;

public partial class TarjetaFormPopup : Popup
{
    private readonly Action<TarjetaModel?> _onResult;
    private readonly TarjetaModel?         _tarjetaEditando;

    public TarjetaFormPopup(Action<TarjetaModel?> onResult, TarjetaModel? tarjeta = null)
    {
        InitializeComponent();
        _onResult        = onResult;
        _tarjetaEditando = tarjeta;

        UIHelpers.AjustarAnchoPopup(ContenedorPopup);

        if (tarjeta != null)
        {
            LblTitulo.Text    = "Editar tarjeta";
            BtnAccion.Text    = "Guardar";
            EntryAlias.Text   = tarjeta.Alias;
            EntryDigitos.Text = tarjeta.UltimosDigitos;
            LblContador.Text  = $"{tarjeta.UltimosDigitos.Length}/4";
        }

        ActualizarBoton();
    }

    private void OnAliasChanged(object sender, TextChangedEventArgs e) => ActualizarBoton();

    private void OnDigitosChanged(object sender, TextChangedEventArgs e)
    {
        // Filtrar solo dígitos y limitar a 4
        var texto = new string((e.NewTextValue ?? string.Empty).Where(char.IsDigit).Take(4).ToArray());
        if (EntryDigitos.Text != texto)
        {
            EntryDigitos.Text = texto;
            return;
        }

        var len = texto.Length;
        LblContador.Text = $"{len}/4";
        VisualStateManager.GoToState(LblContador, len == 0 ? "Empty" : len == 4 ? "Valid" : "Invalid");

        // Al llegar a 4 dígitos cerrar el teclado — impide escribir más
        if (len == 4)
            EntryDigitos.Unfocus();

        ActualizarBoton();
    }

    private void ActualizarBoton()
    {
        var aliasOk   = !string.IsNullOrWhiteSpace(EntryAlias.Text);
        var digitosOk = (EntryDigitos.Text?.Length ?? 0) == 4 && (EntryDigitos.Text?.All(char.IsDigit) ?? false);

        BtnAccion.IsEnabled = aliasOk && digitosOk;
    }

    private async void OnCancelar(object sender, EventArgs e)
    {
        _onResult(null);
        await CloseAsync(CancellationToken.None);
    }

    private async void OnAceptar(object sender, EventArgs e)
    {
        _onResult(new TarjetaModel
        {
            Id             = _tarjetaEditando?.Id ?? Guid.NewGuid().ToString(),
            Alias          = EntryAlias.Text.Trim(),
            UltimosDigitos = EntryDigitos.Text,
        });

        await CloseAsync(CancellationToken.None);
    }
}
