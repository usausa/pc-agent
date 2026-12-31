namespace PcAgent.Diagnostics.Actions;

[Collection<ConsoleGroup>]
public sealed class MaintenanceServiceTests
{
    private static readonly DateTime Old = DateTime.UtcNow.AddDays(-2);

    [Fact]
    public void RecentTemporaryFilesAreExcluded()
    {
        // Arrange
        using var directory = new TestDirectory();
        var oldFile = WriteOld(directory, "old.txt", 10);
        directory.Write("new.txt", "sample");
        WriteOld(directory, @"old\sub\file.txt", 20);
        WriteOld(directory, @"used\file.txt", 30);
        directory.Write(@"used\sub\new.txt", "sample");
        SetOld(directory, @"old\sub", "old", @"used\sub", "used");

        // Act
        var plan = PlanTemp(directory);

        // Assert
        Assert.Equal([new CleanupItem(Path.Combine(directory.Root, "old"), 20), new CleanupItem(oldFile, 10)], plan.Items.OrderBy(static x => x.Path, StringComparer.Ordinal));
        Assert.Equal(30, plan.TotalBytes);
    }

    [Fact]
    public async Task LinkInTemporaryDirectoryIsExcluded()
    {
        // Arrange
        using var directory = new TestDirectory();
        using var target = new TestDirectory();
        WriteOld(target, "file.txt", 10);
        WriteOld(directory, @"old\file.txt", 20);
        await CreateLinkAsync(Path.Combine(directory.Root, "link"), target.Root);
        await CreateLinkAsync(Path.Combine(directory.Root, "old", "link"), target.Root);
        SetOld(directory, "link", @"old\link", "old");

        // Act
        var plan = PlanTemp(directory);

        // Assert
        Assert.Equal([new CleanupItem(Path.Combine(directory.Root, "old"), 20)], plan.Items);
    }

    [Fact]
    public async Task OnlyProjectOutputIsPlanned()
    {
        // Arrange
        using var directory = new TestDirectory();
        using var target = new TestDirectory();
        target.Write(@"app\app.csproj", string.Empty);
        target.Write(@"app\bin\app.dll", "sample");
        directory.Write(@"app\app.csproj", string.Empty);
        directory.Write(@"app\bin\Debug\app.dll", "sample");
        directory.Write(@"app\obj\app.cache", "sample");
        directory.Write(@"tools\bin\tool.exe", "sample");
        await CreateLinkAsync(Path.Combine(directory.Root, "link"), target.Root);

        // Act
        var plan = MaintenanceService.PlanBinObj([directory.Root]);

        // Assert
        Assert.Equal(
            [new CleanupItem(Path.Combine(directory.Root, "app", "bin"), 6), new CleanupItem(Path.Combine(directory.Root, "app", "obj"), 6)],
            plan.Items.OrderBy(static x => x.Path, StringComparer.Ordinal));
    }

    [Fact]
    public async Task ExecuteDoesNotDeleteTargetOfLink()
    {
        // Arrange
        using var directory = new TestDirectory();
        using var target = new TestDirectory();
        var file = target.Write("file.txt", "sample");
        directory.Write(@"app\app.csproj", string.Empty);
        directory.Write(@"app\bin\app.dll", "sample");
        await CreateLinkAsync(Path.Combine(directory.Root, "app", "bin", "link"), target.Root);

        // Act
        var result = MaintenanceService.Execute(MaintenanceService.PlanBinObj([directory.Root]));

        // Assert
        Assert.Equal(new CleanupResult(1, 0, 6), result);
        Assert.False(Directory.Exists(Path.Combine(directory.Root, "app", "bin")));
        Assert.True(File.Exists(file));
    }

    private static CleanupPlan PlanTemp(TestDirectory directory)
    {
        var previous = Environment.GetEnvironmentVariable("TMP");
        Environment.SetEnvironmentVariable("TMP", directory.Root);
        try
        {
            return MaintenanceService.PlanTemp();
        }
        finally
        {
            Environment.SetEnvironmentVariable("TMP", previous);
        }
    }

    private static string WriteOld(TestDirectory directory, string path, int size)
    {
        var file = directory.Write(path, new string('x', size));
        File.SetCreationTimeUtc(file, Old);
        File.SetLastWriteTimeUtc(file, Old);
        return file;
    }

    private static void SetOld(TestDirectory directory, params IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            Directory.SetCreationTimeUtc(Path.Combine(directory.Root, path), Old);
            Directory.SetLastWriteTimeUtc(Path.Combine(directory.Root, path), Old);
        }
    }

    private static async Task CreateLinkAsync(string path, string target)
    {
        var result = await ShellExecutor.ExecuteAsync($"mklink /J \"{path}\" \"{target}\"", 30, false, TestContext.Current.CancellationToken);
        Assert.Equal(0, result.ExitCode);
    }
}
