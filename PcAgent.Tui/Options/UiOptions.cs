namespace PcAgent.Tui.Options;

// 入力補完エンジン。
public enum CompletionEngine
{
    // PrettyPrompt を使用する。
    PrettyPrompt,

    // 自前の簡易補完を使用する。
    Builtin,
}

// UI(TUI)に関する設定。
public sealed class UiOptions
{
    // 設定セクション名。
    public const string SectionName = "Ui";

    // 入力補完エンジン。
    public CompletionEngine CompletionEngine { get; set; } = CompletionEngine.PrettyPrompt;
}
