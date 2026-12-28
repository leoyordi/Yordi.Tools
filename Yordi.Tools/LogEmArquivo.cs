using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Yordi.Tools;

public sealed class OpcoesDeLog
{
    /// <summary>Relativa conta da pasta do programa.</summary>
    public string Pasta { get; set; } = "Logs";
    /// <summary>O começo do nome do arquivo. Cada programa que grava na mesma pasta precisa do seu.</summary>
    public string Nome { get; set; } = Assembly.GetEntryAssembly()?.GetName().Name ?? "programa";
    /// <summary>Os mais velhos são apagados. Zero guarda para sempre.</summary>
    public int DiasGuardados { get; set; } = 30;
    public TimeProvider Relogio { get; set; } = TimeProvider.System;
}

public static class LogEmArquivoExtensions
{
    /// <summary>Log em arquivo, um por dia. O nível se escolhe como o de qualquer outro, na seção Logging da configuração.</summary>
    public static ILoggingBuilder AddArquivo(this ILoggingBuilder log, Action<OpcoesDeLog>? configura = null)
    {
        var opcoes = new OpcoesDeLog();
        configura?.Invoke(opcoes);
        // Por fábrica, para o contêiner descartar ao encerrar: é o que grava as últimas linhas.
        log.Services.AddSingleton<ILoggerProvider>(_ => new LogEmArquivo(opcoes));
        return log;
    }
}

/// <summary>
/// Quem registra não espera o disco: a linha entra em uma fila, e uma tarefa grava. A exceção é <see cref="LogLevel.Critical"/>,
/// que só volta depois de gravado, porque costuma ser a última linha antes de o programa cair.
/// </summary>
public sealed class LogEmArquivo : ILoggerProvider
{
    private sealed record Linha(DateTimeOffset Hora, string Texto, TaskCompletionSource? Gravada);

    private const int Capacidade = 10_000;
    private static readonly TimeSpan _limite = TimeSpan.FromSeconds(3);

    private readonly OpcoesDeLog _opcoes;
    private readonly string _pasta;
    private readonly Channel<Linha> _fila = Channel.CreateBounded<Linha>(new BoundedChannelOptions(Capacidade) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly CancellationTokenSource _desiste = new();
    private readonly Task _gravacao;
    private int _perdidas;
    private DateOnly _limpoEm;

    public LogEmArquivo(OpcoesDeLog opcoes)
    {
        _opcoes = opcoes;
        _pasta = Arquivos.Caminho(opcoes.Pasta);
        _gravacao = Task.Run(GravaAsync);
        AppDomain.CurrentDomain.ProcessExit += AoSair;
    }

    public ILogger CreateLogger(string categoria) => new Registrador(this, categoria[(categoria.LastIndexOf('.') + 1)..]);

    /// <summary>Grava o que está na fila e para.</summary>
    public void Dispose()
    {
        AppDomain.CurrentDomain.ProcessExit -= AoSair;
        _fila.Writer.TryComplete();
        _desiste.CancelAfter(_limite);
        _gravacao.Wait(_limite * 2);
    }

    private void AoSair(object? quem, EventArgs e) => Dispose();

    private void Registra(LogLevel nivel, string categoria, string mensagem, Exception? erro)
    {
        var hora = _opcoes.Relogio.GetLocalNow();
        var texto = new StringBuilder($"{hora:yyyy-MM-dd HH:mm:ss.fff} {Nome(nivel)} {categoria}: {mensagem}");
        if (erro != null)
        {
            texto.Append('\n').Append(erro);
            foreach (DictionaryEntry d in erro.Data)
                texto.Append($"\n{d.Key} = {d.Value}");
        }
        // Só a primeira linha de um registro começa na margem: dá para separar um do outro.
        texto.Replace("\r", "").Replace("\n", $"{Environment.NewLine}    ").Append(Environment.NewLine);

        var linha = new Linha(hora, texto.ToString(), nivel == LogLevel.Critical ? new(TaskCreationOptions.RunContinuationsAsynchronously) : null);
        // Com o disco parado, perder linha é melhor do que parar o programa ou acabar com a memória.
        if (!_fila.Writer.TryWrite(linha))
            Interlocked.Increment(ref _perdidas);
        else
            linha.Gravada?.Task.Wait(_limite);
    }

    private async Task GravaAsync()
    {
        var lote = new List<Linha>();
        while (await _fila.Reader.WaitToReadAsync().ConfigureAwait(false))
        {
            while (lote.Count < 1000 && _fila.Reader.TryRead(out var linha))
                lote.Add(linha);
            int perdidas = Interlocked.Exchange(ref _perdidas, 0);
            if (perdidas > 0)
                lote.Add(new(lote[^1].Hora, $"{lote[^1].Hora:yyyy-MM-dd HH:mm:ss.fff} {Nome(LogLevel.Warning)} log: {perdidas} linhas perdidas, o disco não acompanhou{Environment.NewLine}", null));

            foreach (var dia in lote.GroupBy(l => DateOnly.FromDateTime(l.Hora.DateTime)))
                if (!await GravaAsync(dia.Key, string.Concat(dia.Select(l => l.Texto))).ConfigureAwait(false))
                    return;
            foreach (var linha in lote)
                linha.Gravada?.TrySetResult();
            lote.Clear();
        }
    }

    /// <summary>Insiste até o disco aceitar. Falso se o programa está encerrando e não deu.</summary>
    private async Task<bool> GravaAsync(DateOnly dia, string texto)
    {
        while (true)
        {
            try
            {
                Directory.CreateDirectory(_pasta);
                using (var arquivo = new FileStream(Path.Combine(_pasta, $"{_opcoes.Nome}_{dia:yyyy-MM-dd}.log"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                    arquivo.Write(Encoding.UTF8.GetBytes(texto));
                if (dia > _limpoEm)
                {
                    _limpoEm = dia;
                    ApagaVelhos(dia);
                }
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (_desiste.IsCancellationRequested)
                    return false;
                try { await Task.Delay(500, _desiste.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
        }
    }

    private void ApagaVelhos(DateOnly hoje)
    {
        if (_opcoes.DiasGuardados <= 0)
            return;
        foreach (string arquivo in Directory.EnumerateFiles(_pasta, $"{_opcoes.Nome}_*.log"))
        {
            // Pela data do nome: a do arquivo muda ao copiar.
            string data = Path.GetFileNameWithoutExtension(arquivo)[(_opcoes.Nome.Length + 1)..];
            if (!DateOnly.TryParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia) || dia >= hoje.AddDays(-_opcoes.DiasGuardados))
                continue;
            try { File.Delete(arquivo); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // fica para amanhã
        }
    }

    private static string Nome(LogLevel nivel) => nivel switch
    {
        LogLevel.Trace => "RASTRO",
        LogLevel.Debug => "DEPURA",
        LogLevel.Information => "INFO  ",
        LogLevel.Warning => "AVISO ",
        LogLevel.Error => "ERRO  ",
        _ => "GRAVE ",
    };

    private sealed class Registrador(LogEmArquivo dono, string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel nivel) => nivel != LogLevel.None;

        public void Log<TState>(LogLevel nivel, EventId id, TState estado, Exception? erro, Func<TState, Exception?, string> formata)
        {
            if (IsEnabled(nivel))
                dono.Registra(nivel, categoria, formata(estado, erro), erro);
        }
    }
}
