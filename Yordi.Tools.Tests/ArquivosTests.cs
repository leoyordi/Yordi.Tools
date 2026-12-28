using System.ComponentModel;
using System.Text;

namespace Yordi.Tools.Tests;

public class ArquivosTests : ComPasta
{
    public enum Modo { [Description("Automático")] Auto = 5, Manual = 1 }
    public class Config { public string Nome { get; set; } = ""; public Modo Modo { get; set; } public int? Porta { get; set; } }

    private ArquivoJson<Config> Arquivo => new(Em(@"sub\config.json"));

    [Fact]
    public void Grava_e_le_o_mesmo_e_o_texto_e_para_gente()
    {
        Assert.Null(Arquivo.Le());
        Arquivo.Grava(new() { Nome = "São José", Modo = Modo.Auto });
        var c = Arquivo.Le()!;
        Assert.Equal(("São José", Modo.Auto, null), (c.Nome, c.Modo, c.Porta));
        string texto = File.ReadAllText(Arquivo.Caminho);
        Assert.Contains("\"Nome\": \"São José\"", texto);
        Assert.Contains("\"Modo\": \"Auto\"", texto);
        Assert.Single(Directory.GetFiles(Em("sub"))); // não sobra provisório
    }

    [Fact]
    public void Aceita_o_que_se_escreve_a_mao()
    {
        Arquivos.GravaTexto(Arquivo.Caminho, "{ // comentário\n \"nome\": \"x\", \"modo\": 1, }");
        Assert.Equal(("x", Modo.Manual), (Arquivo.Le()!.Nome, Arquivo.Le()!.Modo));
    }

    [Theory, InlineData(""), InlineData("{ \"Nome\": \"x\""), InlineData("null"), InlineData("{ \"Porta\": \"abc\" }")]
    public void Estragado_nao_parece_inexistente(string texto)
    {
        Arquivos.GravaTexto(Arquivo.Caminho, texto);
        var e = Assert.Throws<InvalidDataException>(() => Arquivo.Le());
        Assert.Contains("config.json", e.Message);
    }

    private sealed class Explode { public int X => throw new InvalidOperationException(); }

    [Fact]
    public void Falha_ao_gravar_deixa_o_antigo()
    {
        Arquivos.GravaTexto(Em("a.json"), "antigo");
        Assert.ThrowsAny<Exception>(() => new ArquivoJson<Explode>(Em("a.json")).Grava(new()));
        using (File.Open(Em("a.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.ThrowsAny<Exception>(() => Arquivos.GravaTexto(Em("a.json"), "novo"));
        Assert.Equal("antigo", File.ReadAllText(Em("a.json")));
        Assert.Single(Directory.GetFiles(Pasta));
    }

    [Fact]
    public async Task Espera_quem_segura_o_arquivo_por_instantes()
    {
        Arquivos.GravaTexto(Em("a.txt"), "antigo");
        var preso = File.Open(Em("a.txt"), FileMode.Open, FileAccess.Read, FileShare.Read);
        var gravacao = Task.Run(() => Arquivos.GravaTexto(Em("a.txt"), "novo"));
        await Task.Delay(120);
        preso.Dispose();
        await gravacao;
        Assert.Equal("novo", Arquivos.LeTexto(Em("a.txt")));
    }

    [Fact]
    public async Task Quem_le_enquanto_outro_grava_ve_sempre_um_inteiro()
    {
        var arquivo = Arquivo;
        arquivo.Grava(new() { Nome = new('0', 20_000) });
        var grava = Task.Run(() => { for (int i = 1; i <= 50; i++) arquivo.Grava(new() { Nome = new((char)('0' + i % 10), 20_000) }); });
        while (!grava.IsCompleted)
            Assert.Single(arquivo.Le()!.Nome.Distinct());
        await grava;
    }

    [Fact]
    public void Descobre_a_codificacao()
    {
        const string texto = "Ação – 10 €";
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        foreach (var c in new[] { new UTF8Encoding(false), Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32, Encoding.GetEncoding(1252) })
        {
            File.WriteAllText(Em("t.txt"), texto, c);
            Assert.Equal(texto, Arquivos.LeTexto(Em("t.txt")));
        }
    }

    [Fact]
    public void Relativo_conta_da_pasta_do_programa()
    {
        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "Configs", "a.json"), new ArquivoJson<Config>(@"Configs\a.json").Caminho);
        Assert.Equal(Em("a.json"), Arquivos.Caminho(Em("a.json")));
    }

    [Fact]
    public void Enum_descrito()
    {
        Assert.Equal("Automático", Modo.Auto.Descricao());
        Assert.Equal("7", ((Modo)7).Descricao());
        Assert.Equal([new(Modo.Manual, "Manual"), new(Modo.Auto, "Automático")], Enums.Lista<Modo>());
    }

    [Fact]
    public void Brasilia_de_qualquer_instante()
    {
        var b = Brasilia.De(new DateTimeOffset(2026, 12, 28, 23, 30, 0, TimeSpan.Zero));
        Assert.Equal((28, 20, -3), (b.Day, b.Hour, b.Offset.Hours));
        Assert.Equal(-2, Brasilia.De(new DateTimeOffset(2018, 12, 1, 12, 0, 0, TimeSpan.Zero)).Offset.Hours); // ainda havia horário de verão
    }
}
