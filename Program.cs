using System.Net;
using System.Net.Sockets;
using System.Text;

class Program
{
    static async Task Main(string[] args)
    {
        int port = 8080;
        if (args.Length > 0 && int.TryParse(args[0], out int customPort))
        {
            port = customPort;
        }

        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine($"Proxy server started on port {port}...");
        Console.WriteLine("Press Ctrl+C to stop.");

        try
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = HandleClientAsync(client);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Listener error: {ex.Message}");
        }
        finally
        {
            listener.Stop();
        }
    }

    static async Task HandleClientAsync(TcpClient client)
    {
        string clientInfo = client.Client.RemoteEndPoint?.ToString() ?? "Unknown";
        try
        {
            using (client)
            using (var clientStream = client.GetStream())
            {
                // Read the first line of the request
                byte[] buffer = new byte[8192];
                int bytesRead = await clientStream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) return;

                string requestHeader = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                string[] lines = requestHeader.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                if (lines.Length == 0) return;

                string firstLine = lines[0];
                string[] parts = firstLine.Split(' ');
                if (parts.Length < 3) return;

                string method = parts[0].ToUpper();
                string url = parts[1];

                if (method == "CONNECT")
                {
                    // HTTPS Tunneling
                    await HandleConnectAsync(clientStream, url, clientInfo);
                }
                else
                {
                    // HTTP Proxying
                    await HandleHttpAsync(clientStream, buffer, bytesRead, method, url, clientInfo);
                }
            }
        }
        catch (Exception ex)
        {
            // Quietly ignore connection resets or other common networking errors
            if (ex is not IOException && ex is not SocketException)
            {
                Console.WriteLine($"[{clientInfo}] Error: {ex.Message}");
            }
        }
    }

    static async Task HandleConnectAsync(NetworkStream clientStream, string target, string clientInfo)
    {
        var hostPort = target.Split(':');
        string host = hostPort[0];
        int port = hostPort.Length > 1 ? int.Parse(hostPort[1]) : 443;

        Console.WriteLine($"[{clientInfo}] CONNECT {host}:{port}");

        using (var server = new TcpClient())
        {
            try
            {
                await server.ConnectAsync(host, port);
                using (var serverStream = server.GetStream())
                {
                    var response = Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n");
                    await clientStream.WriteAsync(response, 0, response.Length);

                    var t1 = serverStream.CopyToAsync(clientStream);
                    var t2 = clientStream.CopyToAsync(serverStream);
                    await Task.WhenAny(t1, t2);
                }
            }
            catch (Exception ex)
            {
                if (ex is not IOException && ex is not SocketException)
                {
                    Console.WriteLine($"[{clientInfo}] Connect error to {host}:{port}: {ex.Message}");
                }
            }
        }
    }

    static async Task HandleHttpAsync(NetworkStream clientStream, byte[] initialBuffer, int initialBytesRead, string method, string url, string clientInfo)
    {
        Uri uri;
        try
        {
            uri = new Uri(url);
        }
        catch
        {
            // If URL is not absolute, it might be relative (though unusual for a proxy request)
            return;
        }

        string host = uri.Host;
        int port = uri.Port;

        Console.WriteLine($"[{clientInfo}] {method} {host}:{port}{uri.PathAndQuery}");

        using (var server = new TcpClient())
        {
            try
            {
                await server.ConnectAsync(host, port);
                using (var serverStream = server.GetStream())
                {
                    // Forward the initial request we already read
                    await serverStream.WriteAsync(initialBuffer, 0, initialBytesRead);

                    var t1 = serverStream.CopyToAsync(clientStream);
                    var t2 = clientStream.CopyToAsync(serverStream);
                    await Task.WhenAny(t1, t2);
                }
            }
            catch (Exception ex)
            {
                if (ex is not IOException && ex is not SocketException)
                {
                    Console.WriteLine($"[{clientInfo}] HTTP error to {host}:{port}: {ex.Message}");
                }
            }
        }
    }
}
