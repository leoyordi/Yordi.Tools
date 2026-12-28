namespace Yordi.Tools.Tests;

public class CriptoTests
{
    [Fact]
    public void Decifra_so_com_a_mesma_senha_e_o_texto_intacto()
    {
        var c = new Cripto("senha");
        string cifrado = c.Cifra("segredo ção");
        Assert.Equal("segredo ção", c.Decifra(cifrado));
        Assert.Equal("segredo ção", new Cripto("senha").Decifra(cifrado));
        Assert.NotEqual(cifrado, c.Cifra("segredo ção"));
        Assert.Equal("", c.Decifra(c.Cifra("")));

        Assert.Null(new Cripto("Senha").Decifra(cifrado));
        var bytes = Convert.FromBase64String(cifrado);
        bytes[^1] ^= 1;
        Assert.Null(c.Decifra(Convert.ToBase64String(bytes)));
        Assert.Null(c.Decifra("não é base64"));
        Assert.Null(c.Decifra(""));
        Assert.Null(c.Decifra("AAAA"));
    }
}
