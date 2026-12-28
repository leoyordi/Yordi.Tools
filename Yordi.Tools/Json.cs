using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Yordi.Tools;

/// <summary>JSON para gente ler e editar: enum pelo nome, acento sem código, comentário e vírgula sobrando aceitos na leitura.</summary>
public static class Json
{
    /// <summary>Para usar direto no JsonSerializer: bytes, streams, tipos que só se conhecem em execução.</summary>
    public static JsonSerializerOptions Opcoes { get; } = Cria(identado: false);
    internal static JsonSerializerOptions Identado { get; } = Cria(identado: true);

    public static string ToJson<T>(this T objeto, bool identado = false) => JsonSerializer.Serialize(objeto, identado ? Identado : Opcoes);

    /// <summary>Texto inválido é <see cref="JsonException"/>, com a linha: não se confunde com texto que diz nulo.</summary>
    public static T? De<T>(string texto) => JsonSerializer.Deserialize<T>(texto, Opcoes);

    private static JsonSerializerOptions Cria(bool identado)
    {
        var opcoes = new JsonSerializerOptions
        {
            WriteIndented = identado,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() },
        };
        opcoes.MakeReadOnly(populateMissingResolver: true);
        return opcoes;
    }
}
