using System.Text.Json;

namespace Yordi.Tools;

/// <summary>
/// Um objeto guardado em um arquivo JSON: configuração, preferências. <c>var config = arquivo.Le() ?? new();</c>
/// </summary>
/// <param name="caminho">Relativo conta da pasta do programa.</param>
public sealed class ArquivoJson<T>(string caminho) where T : class
{
    private readonly Lock _vez = new();

    public string Caminho { get; } = Arquivos.Caminho(caminho);

    /// <summary>
    /// Nulo só se o arquivo não existe. Arquivo estragado é <see cref="InvalidDataException"/>: se parecesse que não existe,
    /// o programa gravaria o padrão por cima do que dava para consertar.
    /// </summary>
    public T? Le()
    {
        try
        {
            return JsonSerializer.Deserialize<T>(Arquivos.LeTexto(Caminho), Json.Opcoes) ?? throw new InvalidDataException($"{Caminho} está vazio de conteúdo (null).");
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return null; }
        catch (JsonException e) { throw new InvalidDataException($"{Caminho} não é um {typeof(T).Name} válido: {e.Message}", e); }
    }

    /// <summary>Por inteiro ou nada.</summary>
    public void Grava(T objeto)
    {
        string texto = objeto.ToJson(identado: true);
        lock (_vez)
            Arquivos.GravaTexto(Caminho, texto);
    }
}
