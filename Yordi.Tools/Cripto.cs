using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Yordi.Tools;

/// <summary>
/// Cifra texto com uma senha: para não deixar segredo legível em arquivo ou banco. Quem tem o programa e a senha decifra.
/// Para guardar a senha de um usuário, não use isto: use um hash (Rfc2898DeriveBytes.Pbkdf2).
/// </summary>
public sealed class Cripto(string senha)
{
    // versão (1) | sal (16) | nonce (12) | selo (16) | texto cifrado
    private const byte Versao = 1;
    private const int Sal = 16, Nonce = 12, Selo = 16, Cabecalho = 1 + Sal + Nonce + Selo, Voltas = 600_000;

    // Derivar a chave é lento de propósito (décimos de segundo): uma vez por sal.
    private readonly ConcurrentDictionary<string, byte[]> _chaves = new();
    private readonly byte[] _sal = RandomNumberGenerator.GetBytes(Sal);

    /// <summary>O mesmo texto sai diferente a cada vez.</summary>
    public string Cifra(string texto)
    {
        byte[] claro = Encoding.UTF8.GetBytes(texto), tudo = new byte[Cabecalho + claro.Length];
        tudo[0] = Versao;
        _sal.CopyTo(tudo, 1);
        var nonce = tudo.AsSpan(1 + Sal, Nonce);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(Chave(_sal), Selo);
        aes.Encrypt(nonce, claro, tudo.AsSpan(Cabecalho), tudo.AsSpan(1 + Sal + Nonce, Selo));
        return Convert.ToBase64String(tudo);
    }

    /// <summary>Nulo se a senha é outra, ou se o texto foi alterado ou não saiu de <see cref="Cifra"/>.</summary>
    public string? Decifra(string cifrado)
    {
        var tudo = new byte[cifrado.Length];
        if (!Convert.TryFromBase64String(cifrado, tudo, out int tamanho) || tamanho < Cabecalho || tudo[0] != Versao)
            return null;
        var claro = new byte[tamanho - Cabecalho];
        using var aes = new AesGcm(Chave(tudo[1..(1 + Sal)]), Selo);
        try { aes.Decrypt(tudo.AsSpan(1 + Sal, Nonce), tudo.AsSpan(Cabecalho, claro.Length), tudo.AsSpan(1 + Sal + Nonce, Selo), claro); }
        catch (AuthenticationTagMismatchException) { return null; }
        return Encoding.UTF8.GetString(claro);
    }

    private byte[] Chave(byte[] sal) => _chaves.GetOrAdd(Convert.ToHexString(sal), _ => Rfc2898DeriveBytes.Pbkdf2(senha, sal, Voltas, HashAlgorithmName.SHA256, 32));
}
