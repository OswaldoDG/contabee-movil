using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>Lista de requisitos de la contraseña; cada palomita se enciende al cumplirse.</summary>
public partial class RequisitosContrasenaView : ContentView
{
    public static readonly BindableProperty ContrasenaProperty =
        BindableProperty.Create(nameof(Contrasena), typeof(string), typeof(RequisitosContrasenaView),
            propertyChanged: (b, _, _) => ((RequisitosContrasenaView)b).Revisar());

    public string? Contrasena
    {
        get => (string?)GetValue(ContrasenaProperty);
        set => SetValue(ContrasenaProperty, value);
    }

    public RequisitosContrasenaView()
    {
        InitializeComponent();
        Revisar();
    }

    private void Revisar()
    {
        var texto = Contrasena ?? string.Empty;
        Marcar(IconMin6, RequisitosContrasena.TieneLongitud(texto));
        Marcar(IconMayus, RequisitosContrasena.TieneMayuscula(texto));
        Marcar(IconNumero, RequisitosContrasena.TieneNumero(texto));
        Marcar(IconEspecial, RequisitosContrasena.TieneEspecial(texto));
    }

    private static void Marcar(Label icono, bool cumple)
    {
        UIHelpers.AsignarColor(icono, Label.TextColorProperty, cumple ? "Success" : "Disabled");
    }
}
