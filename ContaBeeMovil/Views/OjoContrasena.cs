using ContaBeeMovil.Helpers;
using Syncfusion.Maui.Toolkit.TextInputLayout;

namespace ContaBeeMovil.Views;

/// <summary>
/// Ojo para mostrar u ocultar la contraseña. Va en el TrailingView de un SfTextInputLayout.
/// El ojo propio del control (EnablePasswordVisibilityToggle) toma el color del borde y cambia al enfocar.
/// </summary>
public class OjoContrasena : Label
{
    public OjoContrasena()
    {
        SetDynamicResource(StyleProperty, "Icono20");
        FontFamily = Fonts.FluentUIFilled.FontFamily;
        UIHelpers.AsignarColor(this, TextColorProperty, "SecondaryText");
        WidthRequest = 40;
        HeightRequest = 44;
        HorizontalTextAlignment = TextAlignment.Center;
        VerticalTextAlignment = TextAlignment.Center;
        Pintar(oculta: true);

        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => Alternar();
        GestureRecognizers.Add(toque);
    }

    private void Alternar()
    {
        Element? padre = Parent;
        while (padre is not null and not SfTextInputLayout)
            padre = padre.Parent;

        if (padre is not SfTextInputLayout { Content: Entry campo }) return;

        campo.IsPassword = !campo.IsPassword;
        Pintar(campo.IsPassword);
    }

    private void Pintar(bool oculta)
    {
        Text = oculta ? Fonts.FluentUIFilled.eye_20_filled : Fonts.FluentUIFilled.eye_off_20_filled;
        SemanticProperties.SetDescription(this, oculta ? "Mostrar contraseña" : "Ocultar contraseña");
    }
}
