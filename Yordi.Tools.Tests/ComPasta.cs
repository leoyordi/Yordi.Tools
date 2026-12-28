namespace Yordi.Tools.Tests;

public abstract class ComPasta : IDisposable
{
    protected string Pasta { get; } = Path.Combine(Path.GetTempPath(), "Yordi.Tools.Tests", Guid.NewGuid().ToString("N"));
    protected ComPasta() => Directory.CreateDirectory(Pasta);
    protected string Em(string nome) => Path.Combine(Pasta, nome);
    public void Dispose() => Directory.Delete(Pasta, true);
}
