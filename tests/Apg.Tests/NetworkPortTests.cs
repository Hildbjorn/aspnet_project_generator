using System.Net;
using System.Net.Sockets;

using Apg.Generation;

namespace Apg.Tests;

public class NetworkPortTests
{
    [Fact]
    public void Busy_port_is_not_free_and_is_skipped()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var busy = ((IPEndPoint)listener.LocalEndpoint).Port;

        Assert.False(NetworkPort.IsFree(busy));
        Assert.Equal(0, NetworkPort.FindFree(busy, attempts: 1));
    }

    [Fact]
    public void Free_port_is_used_as_is()
    {
        int port;
        using (var listener = new TcpListener(IPAddress.Loopback, 0))
        {
            listener.Start();
            port = ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        Assert.True(NetworkPort.IsFree(port));
        Assert.Equal(port, NetworkPort.FindFree(port, attempts: 1));
    }
}
