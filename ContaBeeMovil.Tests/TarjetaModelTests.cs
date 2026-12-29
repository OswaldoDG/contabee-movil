using System.Text.Json;
using System.Windows.Input;
using ContaBeeMovil.Models;
using Xunit;

namespace ContaBeeMovil.Tests;

/// <summary>
/// La copia local de las tarjetas debe poder leerse siempre: si falla, el inicio de sesión también.
/// </summary>
public class TarjetaModelTests
{
    [Fact]
    public void UnaTarjetaMostradaEnPantallaSeGuardaYSeLee()
    {
        var original = new TarjetaModel
        {
            Alias = "Nómina",
            UltimosDigitos = "1234",
            DeleteCommand = new ComandoVacio(),
            SwipeItemWidth = 270,
        };

        var leida = JsonSerializer.Deserialize<TarjetaModel>(JsonSerializer.Serialize(original))!;

        Assert.Equal((original.Id, "Nómina", "1234"), (leida.Id, leida.Alias, leida.UltimosDigitos));
    }

    [Fact]
    public void SeLeeUnaCopiaGuardadaPorUnaVersionAnterior()
    {
        const string json = """{"Id":"a","Alias":"Nómina","UltimosDigitos":"1234","DeleteCommand":{},"SwipeItemWidth":270}""";

        var leida = JsonSerializer.Deserialize<TarjetaModel>(json)!;

        Assert.Equal(("a", "Nómina", "1234"), (leida.Id, leida.Alias, leida.UltimosDigitos));
    }

    private sealed class ComandoVacio : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { }
    }
}
