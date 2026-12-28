using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Yordi.Tools.Tests;

public class LogEmArquivoTests : ComPasta
{
    private sealed class Relogio : TimeProvider
    {
        public DateTimeOffset Agora = new(2026, 12, 28, 23, 59, 59, 5, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Agora;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private readonly Relogio _relogio = new();
    private LogEmArquivo Novo(int dias = 30) => new(new() { Pasta = Pasta, Nome = "usina", Relogio = _relogio, DiasGuardados = dias });
    private string[] Linhas(string dia = "2026-12-28") => File.ReadAllLines(Em($"usina_{dia}.log"));

    [Fact]
    public void Dispose_grava_tudo_na_ordem_e_cada_dia_no_seu_arquivo()
    {
        using (var log = Novo())
        {
            var l = log.CreateLogger("Yordi.Usina.Servico.Vigia");
            for (int i = 0; i < 5000; i++) l.LogInformation("linha {n}", i);
            _relogio.Agora = _relogio.Agora.AddSeconds(1);
            l.LogWarning("outro dia");
        }
        Assert.Equal(5000, Linhas().Length);
        Assert.Equal("2026-12-28 23:59:59.005 INFO   Vigia: linha 4999", Linhas()[^1]);
        Assert.Equal(["2026-12-29 00:00:00.005 AVISO  Vigia: outro dia"], Linhas("2026-12-29"));
    }

    [Fact]
    public void Erro_vem_com_pilha_e_dados_recuado()
    {
        using (var log = Novo())
        {
            var e = new InvalidOperationException("quebrou\r\n2026-12-28 linha forjada") { Data = { ["Tabela"] = "Carga" } };
            log.CreateLogger("X").LogError(e, "falhou");
        }
        var linhas = Linhas();
        Assert.EndsWith("ERRO   X: falhou", linhas[0]);
        Assert.Contains("InvalidOperationException: quebrou", linhas[1]);
        Assert.Contains("Tabela = Carga", linhas[^1]);
        Assert.All(linhas[1..], l => Assert.StartsWith("    ", l));
    }

    [Fact]
    public void Critico_ja_esta_no_disco_quando_volta()
    {
        using var log = Novo();
        log.CreateLogger("X").LogCritical("vai cair");
        Assert.Contains("GRAVE", LeComOutroAberto());
    }

    private string LeComOutroAberto() => Arquivos.LeTexto(Em("usina_2026-12-28.log"));

    [Fact]
    public void Apaga_os_velhos_e_so_os_dele()
    {
        foreach (string nome in new[] { "usina_2026-11-27.log", "usina_2026-11-28.log", "usina_velho.log", "outro_2020-01-01.log" })
            File.WriteAllText(Em(nome), "");
        using (var log = Novo())
            log.CreateLogger("X").LogInformation("a");
        Assert.Equal(["outro_2020-01-01.log", "usina_2026-11-28.log", "usina_2026-12-28.log", "usina_velho.log"], Directory.GetFiles(Pasta).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task Disco_parado_nao_para_o_programa_e_o_que_se_perdeu_e_contado()
    {
        using (var log = Novo())
        {
            var l = log.CreateLogger("X");
            using (File.Open(Em("usina_2026-12-28.log"), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var tempo = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 20_000; i++) l.LogInformation("{n}", i);
                Assert.True(tempo.ElapsedMilliseconds < 3000);
                await Task.Delay(100);
            }
        }
        var linhas = Linhas();
        int perdidas = linhas.Where(x => x.Contains("linhas perdidas")).Sum(x => int.Parse(x.Split("log: ")[1].Split(' ')[0]));
        Assert.True(perdidas > 0);
        Assert.Equal(20_000, linhas.Count(x => x.Contains(" X: ")) + perdidas);
    }

    [Fact]
    public void Dispose_nao_trava_se_o_disco_nao_volta()
    {
        using var preso = File.Open(Em("usina_2026-12-28.log"), FileMode.Create, FileAccess.Write, FileShare.None);
        var log = Novo();
        log.CreateLogger("X").LogInformation("a");
        var tempo = System.Diagnostics.Stopwatch.StartNew();
        log.Dispose();
        Assert.True(tempo.Elapsed < TimeSpan.FromSeconds(6));
    }

    [Fact]
    public void Pelo_conteiner_respeita_o_nivel_e_grava_ao_descartar()
    {
        using (var servicos = new ServiceCollection().AddLogging(b => b.SetMinimumLevel(LogLevel.Warning).AddArquivo(o => { o.Pasta = Pasta; o.Nome = "usina"; o.Relogio = _relogio; })).BuildServiceProvider())
        {
            var l = servicos.GetRequiredService<ILogger<LogEmArquivoTests>>();
            l.LogInformation("não");
            l.LogWarning("sim");
        }
        Assert.Equal(["2026-12-28 23:59:59.005 AVISO  LogEmArquivoTests: sim"], Linhas());
    }
}
