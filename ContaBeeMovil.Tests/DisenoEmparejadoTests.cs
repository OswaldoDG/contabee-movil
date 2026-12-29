using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace ContaBeeMovil.Tests;

/// <summary>
/// Las pantallas toman letra, esquinas y colores de Resources/Styles. Un valor escrito a mano
/// en una pantalla hace fallar esta prueba. Reglas en .claude/rules/ui.md.
/// </summary>
public class DisenoEmparejadoTests
{
    private static readonly Regex Comentario = new("<!--.*?-->", RegexOptions.Singleline);

    private static readonly Regex EscritoAMano = new("""
        \b(FontSize|CornerRadius)="[\d.,\s]+"|"(FontSize|CornerRadius)"\s+Value="[\d.,\s]+"|\bStrokeShape="RoundRectangle[^"]*"|\S+="\#[0-9A-Fa-f]{3,8}"
        """);

    [Fact]
    public void LasPantallasNoTienenValoresEscritosAMano()
    {
        var errores = new List<string>();
        foreach (var (pantalla, valores) in Pantallas())
        {
            if (valores.Count > 0)
                errores.Add($"{pantalla}: {string.Join(", ", valores)}");
        }

        Assert.True(errores.Count == 0, string.Join(Environment.NewLine, errores));
    }

    private static List<(string Pantalla, List<string> Valores)> Pantallas([CallerFilePath] string estaPrueba = "")
    {
        var app = Path.Combine(Path.GetDirectoryName(estaPrueba)!, "..", "ContaBeeMovil");
        return new[] { "Pages", "Views" }
            .SelectMany(c => Directory.EnumerateFiles(Path.Combine(app, c), "*.xaml", SearchOption.AllDirectories))
            .Append(Path.Combine(app, "AppShell.xaml"))
            .Select(ruta => (
                Path.GetRelativePath(app, ruta).Replace('\\', '/'),
                EscritoAMano.Matches(Comentario.Replace(File.ReadAllText(ruta), "")).Select(m => m.Value).ToList()))
            .ToList();
    }
}
