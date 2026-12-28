using System.ComponentModel;
using System.Reflection;

namespace Yordi.Tools;

/// <summary>Para ComboBox: DisplayMember = "Descricao", ValueMember = "Valor".</summary>
public sealed record ItemDeEnum<T>(T Valor, string Descricao) where T : struct, Enum;

public static class Enums
{
    /// <summary>O texto do <see cref="DescriptionAttribute"/> ou, sem ele, o nome.</summary>
    public static string Descricao(this Enum valor)
    {
        string nome = valor.ToString();
        return valor.GetType().GetField(nome)?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? nome;
    }

    /// <summary>Todos, na ordem do valor.</summary>
    public static IReadOnlyList<ItemDeEnum<T>> Lista<T>() where T : struct, Enum => [.. Enum.GetValues<T>().Select(v => new ItemDeEnum<T>(v, v.Descricao()))];
}
