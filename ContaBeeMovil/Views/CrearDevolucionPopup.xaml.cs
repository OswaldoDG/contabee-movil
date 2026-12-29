using CommunityToolkit.Maui.Views;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Device;

namespace ContaBeeMovil.Views;

public partial class CrearDevolucionPopup : Popup
{
    private readonly Action<string?> _onResult;

    public CrearDevolucionPopup(Action<string?> onResult)
    {
        InitializeComponent();
        _onResult = onResult;

        UIHelpers.AjustarAnchoPopup(ContenedorPopup);

        var creditos = AppState.Instance.Licenciamiento?.CreditosColabDisponibles ?? 0;
        BadgeColab.IsVisible       = creditos > 0;
        BadgeSinCreditos.IsVisible = creditos <= 0;
        LblCreditosColab.Text      = $"{creditos} créditos";
    }

    private async void OnCancelar(object sender, EventArgs e)
    {
        _onResult(null);
        await CloseAsync(CancellationToken.None);
    }

    private async void OnCrear(object sender, EventArgs e)
    {
        _onResult(EntryDescripcion.Text?.Trim());
        await CloseAsync(CancellationToken.None);
    }
}
