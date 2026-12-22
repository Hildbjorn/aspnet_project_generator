using System.Net;
using System.Net.Sockets;

namespace Apg.Generation;

/// <summary>
/// Поиск свободного порта для dev-сервера: 8000 часто уже занят другим
/// проектом (например, Django-версией генератора), и без этого сайт не стартует.
/// </summary>
public static class NetworkPort
{
    public const int DefaultAttempts = 20;

    /// <summary>
    /// Первый свободный порт на <c>127.0.0.1</c> начиная с <paramref name="preferred"/>
    /// или <c>0</c>, если свободных нет.
    /// </summary>
    public static int FindFree(int preferred, int attempts = DefaultAttempts)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(preferred, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

        var last = Math.Min(65535, preferred + attempts - 1);
        for (var port = preferred; port <= last; port++)
        {
            if (IsFree(port))
            {
                return port;
            }
        }

        return 0;
    }

    public static bool IsFree(int port)
    {
        try
        {
            using var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
