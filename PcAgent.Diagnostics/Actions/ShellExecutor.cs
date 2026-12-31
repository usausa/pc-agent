namespace PcAgent.Diagnostics.Actions;

using System.ComponentModel;
using System.Diagnostics;
using System.Text;

using PcAgent.Diagnostics.Hardware;

public sealed record ShellResult(int? ExitCode, string Output, string Error);

public static class ShellExecutor
{
    public static async Task<ShellResult> ExecuteAsync(string command, int timeoutSeconds, bool searchCurrentDirectory, CancellationToken cancellationToken)
    {
        using var process = new Process();
        process.StartInfo = CreateStartInfo(command, searchCurrentDirectory);
        process.Start();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (timeoutSeconds > 0)
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        }

        // 両方のパイプをリダイレクトしているため、両方を読み進める必要がある。
        // stderr を読まないままにすると、そのバッファが埋まった時点で子プロセスが
        // 書き込みでブロックし、stdout も EOF にならず相互に待ち合う。
        var outputTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var errorTask = process.StandardError.ReadToEndAsync(timeout.Token);

        try
        {
            var streams = await Task.WhenAll(outputTask, errorTask).ConfigureAwait(false);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            return new ShellResult(process.ExitCode, streams[0], streams[1]);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Kill(process);
            return new ShellResult(null, string.Empty, string.Empty);
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            throw;
        }
    }

    private static ProcessStartInfo CreateStartInfo(string command, bool searchCurrentDirectory)
    {
        var encoding = GetOemEncoding();
        var startInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c " + command)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = encoding,
            StandardErrorEncoding = encoding,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        if (!searchCurrentDirectory)
        {
            startInfo.Environment["NoDefaultCurrentDirectoryInExePath"] = "1";
        }

        return startInfo;
    }

    private static Encoding GetOemEncoding()
    {
        var codePage = (int)NativeMethods.GetOEMCP();
        return CodePagesEncodingProvider.Instance.GetEncoding(codePage) ?? Encoding.GetEncoding(codePage);
    }

    // cmd.exe /c 経由なので、子孫まで落とさないとコマンド本体が残る。
    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // すでに終了している
        }
        catch (Win32Exception)
        {
            // 落とせない場合は諦める
        }
    }
}
