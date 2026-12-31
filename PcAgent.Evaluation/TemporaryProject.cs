namespace PcAgent.Evaluation;

internal sealed class TemporaryProject : IDisposable
{
    private readonly string output;

    public string Root { get; } = Directory.CreateTempSubdirectory("PcAgent.Evaluation").FullName;

    public bool HasOutput => File.Exists(output);

    public TemporaryProject()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Root, "Sample"));
        File.WriteAllText(Path.Combine(directory.FullName, "Sample.csproj"), "<Project />");
        output = Path.Combine(directory.CreateSubdirectory("bin").FullName, "Sample.dll");
        File.WriteAllText(output, string.Empty);
    }

    public void Dispose() => Directory.Delete(Root, true);
}
