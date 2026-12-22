using System.Runtime.InteropServices;

namespace Apg.Cli;

/// <summary>
/// Определяет, что процесс работает в отдельном окне консоли.
/// Так бывает при двойном клике по <c>apg.exe</c>: окно создаёт сама Windows,
/// и после выхода оно закрывается мгновенно, не давая прочитать вывод.
/// </summary>
public static class ConsoleWindow
{
    public static bool IsOwnedByProcess()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            var processes = new uint[8];
            var count = GetConsoleProcessList(processes, (uint)processes.Length);

            // В общем окне терминала всегда есть оболочка, поэтому только 1 = своё окно.
            return count == 1;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetConsoleProcessList(uint[] processList, uint processCount);
}
