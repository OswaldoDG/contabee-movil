namespace ContaBeeMovil.Helpers;

/// <summary>
/// Animación que resalta una tarjeta de crédito tras una compra.
/// </summary>
public static class AnimacionesCredito
{
    // "+N" flotante con conteo — muestra el valor viejo, sube el badge "+N" y cuenta hasta el nuevo.
    // El caller DEBE restaurar el binding del Label número después de que esta tarea termine.
    public static async Task MasNConConteo(Border border, Label badge, Label numero, int desde, int hasta, Color color)
    {
        var grosorOrig = border.StrokeThickness;
        int n = hasta - desde;

        border.Stroke = new SolidColorBrush(color);
        numero.Text = desde.ToString();   // muestra valor viejo; el caller restaura el binding al terminar

        badge.Text = $"+{n}";
        badge.TranslationY = 0;
        badge.Opacity = 0;
        badge.Scale = 0.3;
        badge.IsVisible = true;

        // Pop del borde sutil (crece poco) + aparición del "+N".
        _ = border.ScaleToAsync(1.05, 160, Easing.CubicOut)
                  .ContinueWith(_ => border.ScaleToAsync(1.0, 240, Easing.CubicIn));

        // El "+N" entra de golpe con overshoot (pop) para que sea bien notorio.
        await Task.WhenAll(
            badge.FadeToAsync(1, 110, Easing.CubicOut),
            badge.ScaleToAsync(1.5, 200, Easing.CubicOut),
            TweenGrosor(border, grosorOrig, 3, 160));
        await badge.ScaleToAsync(1.2, 130, Easing.CubicIn);   // asienta el rebote

        // El "+N" sube y se desvanece mientras el número cuenta hasta el nuevo valor.
        await Task.WhenAll(
            badge.TranslateToAsync(0, -56, 820, Easing.CubicOut),
            badge.FadeToAsync(0, 820, Easing.CubicIn),
            ContarLabel(numero, desde, hasta, 820));

        badge.IsVisible = false;
        badge.TranslationY = 0;
        badge.Scale = 1;
        await TweenGrosor(border, 3, grosorOrig, 200);
        border.ClearValue(Border.StrokeProperty);   // vuelve al del estilo, que cambia con el tema
    }

    // ── Helpers de tween ──────────────────────────────────────────────────────

    private static Task TweenGrosor(Border border, double desde, double hasta, uint duracion)
    {
        var tcs = new TaskCompletionSource();
        new Animation(v => border.StrokeThickness = v, desde, hasta, Easing.CubicInOut)
            .Commit(border, "TweenGrosorCredito", length: duracion, finished: (_, _) => tcs.TrySetResult());
        return tcs.Task;
    }

    private static Task ContarLabel(Label label, int desde, int hasta, uint duracion)
    {
        var tcs = new TaskCompletionSource();
        new Animation(v => label.Text = ((int)Math.Round(v)).ToString(), desde, hasta, Easing.CubicOut)
            .Commit(label, "ContarCredito", length: duracion, finished: (_, _) =>
            {
                label.Text = hasta.ToString();
                tcs.TrySetResult();
            });
        return tcs.Task;
    }
}
