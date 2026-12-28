using ContaBeeMovil.Helpers;
using Foundation;
using UIKit;

namespace ContaBeeMovil;

// Sin escenas, una app compilada con el SDK de iOS 27 truena al arrancar.
// Con escenas, las URLs contabee:// llegan aquí y ya no a AppDelegate.OpenUrl.
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
    // App cerrada → abierta vía URL scheme (cold start)
    public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        base.WillConnect(scene, session, connectionOptions);
        AnimacionEntrada.Preparar(Window);
        ProcesarUrls(connectionOptions.UrlContexts);
    }

    // App en background → foreground vía URL scheme
    public override bool OpenUrl(UIScene scene, NSSet<UIOpenUrlContext> urlContexts)
    {
        var resultado = base.OpenUrl(scene, urlContexts);
        ProcesarUrls(urlContexts);
        return resultado;
    }

    private static void ProcesarUrls(NSSet<UIOpenUrlContext>? urlContexts)
    {
        if (urlContexts == null) return;

        foreach (var contexto in urlContexts)
        {
            var uri = contexto.Url?.AbsoluteString;
            if (string.IsNullOrEmpty(uri)) continue;

            if (uri.StartsWith("contabee://shared-image"))
                // Solo señalar — el acceso al App Group ocurre diferido en SharedImageHandler
                SharedImageHandler.NotifySharedImageScheme();
            else
                DeepLinkHandler.HandleDeepLink(uri);
        }
    }
}
