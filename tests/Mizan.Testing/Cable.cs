using System.Net;
using System.Net.Sockets;

namespace Mizan.Testing;

/// <summary>Is between a service and a server that it needs, and can be cut.</summary>
public sealed class Cable : IDisposable
{
    private readonly string _host;
    private readonly int _port;
    private readonly List<TcpClient> _ends = [];
    private TcpListener? _listener;

    /// <param name="host">Where the server is.</param>
    /// <param name="port">The port of the server.</param>
    public Cable(string host, int port)
    {
        (_host, _port) = (host, port);
        Mend();
        Port = ((IPEndPoint)_listener!.LocalEndpoint).Port;
    }

    /// <summary>What the service has to connect to, on this machine.</summary>
    public int Port { get; }

    /// <summary>Breaks all connections, and makes new ones impossible.</summary>
    public void Cut()
    {
        lock (_ends)
        {
            _listener?.Dispose();
            _listener = null;
            _ends.ForEach(end => end.Close());
            _ends.Clear();
        }
    }

    public void Mend()
    {
        _listener = new TcpListener(IPAddress.Loopback, Port);
        _listener.Start();
        _ = AcceptAsync(_listener);
    }

    public void Dispose() => Cut();

    private async Task AcceptAsync(TcpListener listener)
    {
        try
        {
            while (true)
            {
                _ = ForwardAsync(await listener.AcceptTcpClientAsync(), listener);
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The cable was cut.
        }
    }

    private async Task ForwardAsync(TcpClient service, TcpListener listener)
    {
        using var server = new TcpClient();
        try
        {
            await server.ConnectAsync(_host, _port);
            lock (_ends)
            {
                if (_listener != listener)
                {
                    service.Close();
                    return;
                }

                _ends.AddRange([service, server]);
            }

            // Whichever side hangs up first, the other one is told.
            await Task.WhenAny(
                service.GetStream().CopyToAsync(server.GetStream()),
                server.GetStream().CopyToAsync(service.GetStream()));
        }
        catch (Exception exception) when (exception is IOException or SocketException or InvalidOperationException)
        {
            // The cable was cut.
        }
        finally
        {
            service.Dispose();
        }
    }
}
