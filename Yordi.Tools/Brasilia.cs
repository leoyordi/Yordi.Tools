namespace Yordi.Tools;

/// <summary>A hora de Brasília, qualquer que seja o fuso da máquina ou do servidor.</summary>
public static class Brasilia
{
    // O nome vale no Windows e no Linux.
    public static TimeZoneInfo Fuso { get; } = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    public static DateTimeOffset Agora => De(DateTimeOffset.UtcNow);
    public static DateTimeOffset De(DateTimeOffset instante) => TimeZoneInfo.ConvertTime(instante, Fuso);
}
