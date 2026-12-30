using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Options;
using Notification.Core.Entities;
using Notification.Core.Exceptions;
using Notification.Infrastructure.Email;

namespace Notification.Tests;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task SendAsync_DeliversMessageOverSmtp()
    {
        using var server = new TinySmtpServer();
        var serverTask = server.AcceptOneAsync();
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(server.Port)));

        await sender.SendAsync(
            EmailMessage.Create("ana@example.com", "Welcome", "Your account is ready."),
            CancellationToken.None);
        var received = await serverTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Contains("MAIL FROM:<no-reply@realestate.local>", received.Commands);
        Assert.Contains("RCPT TO:<ana@example.com>", received.Commands);
        Assert.Contains("Subject: Welcome", received.Data);
        Assert.Contains("Your account is ready.", received.Data);
    }

    [Fact]
    public async Task SendAsync_NoServer_ThrowsEmailDeliveryException()
    {
        // Take a free port and close it again, so nothing listens there.
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        var sender = new SmtpEmailSender(Options.Create(CreateOptions(port)));

        await Assert.ThrowsAsync<EmailDeliveryException>(() => sender.SendAsync(
            EmailMessage.Create("ana@example.com", "Welcome", "Body"),
            CancellationToken.None));
    }

    private static SmtpOptions CreateOptions(int port) => new()
    {
        Host = "127.0.0.1",
        Port = port,
        FromAddress = "no-reply@realestate.local",
        TimeoutSeconds = 5,
    };

    /// <summary>Just enough of SMTP to take one message, like Mailpit does.</summary>
    private sealed class TinySmtpServer : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);

        public TinySmtpServer() => listener.Start();

        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public void Dispose() => listener.Stop();

        public async Task<(List<string> Commands, string Data)> AcceptOneAsync()
        {
            using var client = await listener.AcceptTcpClientAsync();
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            await using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };

            var commands = new List<string>();
            var data = new StringBuilder();

            await writer.WriteLineAsync("220 tiny ESMTP ready");

            while (await reader.ReadLineAsync() is { } line)
            {
                commands.Add(line);
                var verb = line.Split(' ')[0].ToUpperInvariant();

                switch (verb)
                {
                    case "EHLO":
                    case "HELO":
                        await writer.WriteLineAsync("250 tiny");
                        break;
                    case "DATA":
                        await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                        while (await reader.ReadLineAsync() is { } dataLine && dataLine != ".")
                        {
                            data.AppendLine(dataLine);
                        }

                        await writer.WriteLineAsync("250 OK");
                        break;
                    case "QUIT":
                        await writer.WriteLineAsync("221 Bye");
                        return (commands, data.ToString());
                    default:
                        await writer.WriteLineAsync("250 OK");
                        break;
                }
            }

            return (commands, data.ToString());
        }
    }
}
