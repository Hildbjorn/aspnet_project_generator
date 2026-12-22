using Apg.Cli;

// Ввод с консоли означает интерактивный запуск: двойной клик по apg.exe
// или обычный запуск из терминала. Перенаправленный stdin — это CI.
var interactive = !Console.IsInputRedirected;

// Окно, созданное двойным кликом, закроется сразу после выхода,
// поэтому в конце ждём Enter, чтобы успеть прочитать справку или ошибку.
var ownWindow = interactive && ConsoleWindow.IsOwnedByProcess();

var code = await ApgApp.RunAsync(args, Console.Out, Console.Error, interactive);

if (ownWindow)
{
    Console.WriteLine();
    Console.WriteLine("Нажмите Enter, чтобы закрыть окно.");
    Console.ReadLine();
}

return code;
