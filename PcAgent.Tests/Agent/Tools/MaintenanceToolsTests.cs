namespace PcAgent.Agent.Tools;

using Microsoft.Extensions.AI;

public sealed class MaintenanceToolsTests
{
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

    private static FunctionCallContent CreateCall(string root) =>
        new("1", nameof(MaintenanceTools.CleanBinObj), new Dictionary<string, object?> { ["root"] = root });
}
