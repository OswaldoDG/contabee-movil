using ContaBeeMovil.Services.IAP;
using Xunit;

namespace ContaBeeMovil.Tests;

public class CuentaDeCompraTests
{
    private static readonly Guid PropioA = Guid.NewGuid();
    private static readonly Guid PropioB = Guid.NewGuid();
    private static readonly Guid Ajeno = Guid.NewGuid();        // el usuario está vinculado, pero no es primario
    private static readonly Guid DeOtroUsuario = Guid.NewGuid();

    private static Guid? Resolver(Guid? guardada, Guid? actual, params Guid[] propias)
        => CuentaDeCompra.Resolver(guardada, actual, propias, [.. propias, Ajeno]);

    [Fact]
    public void Acredita_al_RFC_que_compro_aunque_haya_otro_propio_seleccionado()
        => Assert.Equal(PropioA, Resolver(PropioA, PropioB, PropioA, PropioB));

    [Fact]
    public void Acredita_al_RFC_que_compro_aunque_haya_uno_ajeno_seleccionado()
        => Assert.Equal(PropioA, Resolver(PropioA, Ajeno, PropioA, PropioB));

    [Fact]
    public void Compra_de_otro_usuario_del_celular_no_se_toca()
        => Assert.Null(Resolver(DeOtroUsuario, PropioA, PropioA));

    [Fact]
    public void Compra_atorada_en_un_RFC_ajeno_pasa_al_propio()
        => Assert.Equal(PropioA, Resolver(Ajeno, Ajeno, PropioA));

    [Fact]
    public void Sin_dato_guardado_usa_el_seleccionado_si_es_propio()
        => Assert.Equal(PropioB, Resolver(null, PropioB, PropioA, PropioB));

    [Fact]
    public void Sin_dato_guardado_y_con_uno_ajeno_seleccionado_usa_el_unico_propio()
        => Assert.Equal(PropioA, Resolver(null, Ajeno, PropioA));

    [Fact]
    public void Sin_dato_guardado_y_con_varios_propios_no_adivina()
        => Assert.Null(Resolver(null, Ajeno, PropioA, PropioB));

    [Fact]
    public void Sin_RFC_propios_no_acredita()
        => Assert.Null(Resolver(null, Ajeno));
}
