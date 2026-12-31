namespace PcAgent.Agent.Tools;

using Microsoft.Extensions.AI;

public sealed class MaintenanceToolsTests
{
    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("project")]
    [InlineData(@"\project")]
    [InlineData("C:project")]
    public void RelativeRootIsRejected(string root)
    {
        Assert.Equal("root に絶対パスを指定してください。", MaintenanceTools.CleanBinObj(root));
        Assert.Empty(MaintenanceTools.DescribePlan(CreateCall(root)));
    }

    [Fact]
    public void PlanIsDescribedBeforeDeletion()
    {
        // Arrange
        using var directory = new TestDirectory();
        for (var i = 1; i <= 3; i++)
        {
            directory.Write($@"app{i}\app.csproj", string.Empty);
            directory.Write($@"app{i}\bin\app.dll", new string('x', 1024 * 1024));
            directory.Write($@"app{i}\obj\app.dll", new string('x', 1024 * 1024));
        }

        // Act
        var details = MaintenanceTools.DescribePlan(CreateCall(Path.Combine(directory.Root, "none", "..")));

        // Assert
        Assert.Equal(7, details.Count);
        Assert.Equal($"{directory.Root}: 6 件 / 合計 6.0 MB", details[0]);
        Assert.All(details.Skip(1).Take(5), static x => Assert.EndsWith(" (1.0 MB)", x, StringComparison.Ordinal));
        Assert.Equal("  ... 他 1 件", details[6]);
        Assert.True(File.Exists(Path.Combine(directory.Root, @"app1\bin\app.dll")));
    }

    [Fact]
    public void ResultIsReturned()
    {
        // Arrange
        using var directory = new TestDirectory();
        directory.Write(@"app\app.csproj", string.Empty);
        directory.Write(@"app\bin\app.dll", new string('x', 1024 * 1024));

        // Act
        var text = MaintenanceTools.CleanBinObj(directory.Root);

        // Assert
        Assert.Equal("deleted 1, failed 0, freed 1.0 MB", text);
        Assert.False(Directory.Exists(Path.Combine(directory.Root, @"app\bin")));
    }

    [Fact]
    public void OtherToolHasNoPlan()
    {
        Assert.Empty(MaintenanceTools.DescribePlan(new FunctionCallContent("1", nameof(ShellTools.RunShellCommand))));
    }

    private static FunctionCallContent CreateCall(string root) =>
        new("1", nameof(MaintenanceTools.CleanBinObj), new Dictionary<string, object?> { ["root"] = root });
}
