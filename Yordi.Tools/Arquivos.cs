using System.Text;

namespace Yordi.Tools;

public static class Arquivos
{
    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// Caminho relativo conta da pasta do programa. A pasta corrente não serve: em um serviço do Windows, ela é a System32.
    /// </summary>
    public static string Caminho(string caminho) => Path.GetFullPath(caminho, AppContext.BaseDirectory);

    /// <summary>Descobre a codificação: a que o arquivo declara, UTF-8 ou, se não for UTF-8 válido, a do Windows (1252).</summary>
    public static string LeTexto(string caminho)
    {
        using var arquivo = new FileStream(Caminho(caminho), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var memoria = new MemoryStream();
        arquivo.CopyTo(memoria);
        try { return Le(_utf8); }
        catch (DecoderFallbackException) { return Le(CodePagesEncodingProvider.Instance.GetEncoding(1252)!); }

        string Le(Encoding codificacao)
        {
            memoria.Position = 0;
            using var leitor = new StreamReader(memoria, codificacao, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            return leitor.ReadToEnd();
        }
    }

    /// <summary>
    /// Grava em UTF-8, por inteiro ou nada: uma queda de energia no meio deixa o arquivo antigo, nunca meio arquivo. Cria a pasta.
    /// </summary>
    public static void GravaTexto(string caminho, string texto)
    {
        caminho = Caminho(caminho);
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        string provisorio = $"{caminho}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var arquivo = new FileStream(provisorio, FileMode.CreateNew))
            {
                arquivo.Write(_utf8.GetBytes(texto));
                arquivo.Flush(flushToDisk: true);
            }
            // Antivírus, backup ou leitor seguram o arquivo por instantes.
            for (int tentativa = 1; ; tentativa++)
            {
                try
                {
                    File.Move(provisorio, caminho, overwrite: true);
                    return;
                }
                catch (Exception e) when (tentativa < 10 && e is (IOException or UnauthorizedAccessException)) { Thread.Sleep(50); }
            }
        }
        finally { File.Delete(provisorio); }
    }
}
