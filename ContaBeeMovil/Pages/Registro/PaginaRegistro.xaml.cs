using Contabee.Pages.Registro;
using ContaBeeMovil.Views;

namespace ContaBeeMovil.Pages.Registro;

public partial class PaginaRegistro : ContentPage
{
    public PaginaRegistro(RegistroViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(RegistroViewModel.Password) or nameof(RegistroViewModel.ConfirmarPassword))
                ConfirmarLayout.HasError = !string.IsNullOrEmpty(viewModel.ConfirmarPassword)
                    && viewModel.ConfirmarPassword != viewModel.Password;
        };
    }

    async void OnAvisoPrivacidadTapped(object? sender, TappedEventArgs e)
    {
        var visor = await VisorHtmlPage.DesdeArchivoAsync("Aviso de privacidad", "privacidad.html");
        await Navigation.PushModalAsync(visor);
    }

    async void OnTerminosTapped(object? sender, TappedEventArgs e)
    {
        var visor = await VisorHtmlPage.DesdeArchivoAsync("Términos del servicio", "tos.html");
        await Navigation.PushModalAsync(visor);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = Navigation.PopAsync();
        return true;
    }
}
