// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Net;
using System.Net.Sockets;
using System.Text;
using Avalonia.Platform;

namespace RevitLookup.Desktop.Tests.About.Releases;

/// <summary>
///     Represents a local server with one picture.
/// </summary>
internal sealed class PictureServer : IDisposable
{
    private const string PicturePath = "/picture.png";

    private readonly TcpListener _listener = new(IPAddress.Loopback, port: 0);
    private readonly MemoryStream _picture = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="PictureServer" /> class.
    /// </summary>
    public PictureServer()
    {
        using var picture = AssetLoader.Open(new Uri("avares://RevitLookup.Desktop/Assets/ProductIcon.png"));
        picture.CopyTo(_picture);

        _listener.Start();
        Address = $"http://{_listener.LocalEndpoint}{PicturePath}";
        _ = Task.Run(AcceptAsync);
    }

    /// <summary>
    ///     Gets the address of the picture.
    /// </summary>
    public string Address { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _listener.Dispose();
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                // The client can open a connection and send no request
                _ = RespondAsync(await _listener.AcceptTcpClientAsync());
            }
        }
        catch (Exception exception) when (exception is ObjectDisposedException or SocketException)
        {
        }
    }

    private async Task RespondAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                var requestLine = await reader.ReadLineAsync();
                while (await reader.ReadLineAsync() is { Length: > 0 })
                {
                }

                if (requestLine != $"GET {PicturePath} HTTP/1.1")
                {
                    await stream.WriteAsync("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray());

                    return;
                }

                await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: {_picture.Length}\r\nConnection: close\r\n\r\n"));
                await stream.WriteAsync(_picture.ToArray());
            }
            catch (IOException)
            {
                // The window cancels a request when it draws the notes again
            }
        }
    }
}
