namespace PcAgent;

using System.Globalization;

using Spectre.Console;

internal sealed class ConsoleCapture : IDisposable
{
    private readonly IAnsiConsole previous = AnsiConsole.Console;

    private readonly StringWriter writer = new(CultureInfo.InvariantCulture);

    public string Output => writer.ToString();

    public ConsoleCapture()
    {
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Yes,
            ColorSystem = ColorSystemSupport.NoColors,
            Out = new AnsiConsoleOutput(writer)
        });
        console.Profile.Width = 1000;
        AnsiConsole.Console = console;
    }

    public void Dispose()
    {
        AnsiConsole.Console = previous;
        writer.Dispose();
    }
}
