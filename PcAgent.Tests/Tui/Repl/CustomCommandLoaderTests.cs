namespace PcAgent.Tui.Repl;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Options;
using PcAgent.Tui.Options;

public sealed class CustomCommandLoaderTests
{
    [Fact]
    public void LaterDirectoryIsPreferred()
    {
        // Arrange
        using var directory = new TestDirectory();
        directory.Write(@"global\check.md", "global");
        var name = directory.Write(@"global\file.md", "global");
        var check = directory.Write(@"project\other.md", "---\nname: check\ndescription: project\n---\nproject");
        directory.Write(@"project\broken.md", "---\nname: broken");
        var options = new CustomizationOptions
        {
            CommandsPaths = { Path.Combine(directory.Root, "global"), Path.Combine(directory.Root, "none"), Path.Combine(directory.Root, "project") }
        };
        var conversation = new FakeConversation();
        var loader = new CustomCommandLoader(
            new OptionsWrapper<CustomizationOptions>(options),
            [],
            new ShellRunner(new OptionsWrapper<ActionsOptions>(new ActionsOptions()), new FakeApprovalHandler(true)),
            conversation,
            new AgentResponder(conversation, new LastResponseStore(), new InterruptWatcher()),
            new TestLogger<CustomCommandLoader>());

        // Act
        var commands = loader.Load().Cast<CustomCommand>().OrderBy(static x => x.Name, StringComparer.Ordinal).ToList();

        // Assert
        Assert.Equal([("check", check, "project"), ("file", name, string.Empty)], commands.Select(static x => (x.Name, x.Location, x.Description)));
    }
}
