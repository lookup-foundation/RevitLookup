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

namespace RevitLookup.Testing.Telemetry;

/// <summary>
///     Represents the address at which the dashboard receives the logs.
/// </summary>
internal sealed class TelemetryEndpoint : IDisposable
{
    private readonly HttpListener _listener = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="TelemetryEndpoint" /> class.
    /// </summary>
    public TelemetryEndpoint()
    {
        Address = $"http://localhost:{FindFreePort()}/";
        _listener.Prefixes.Add(Address);
        _listener.Start();
    }

    /// <summary>
    ///     Gets the address of the endpoint.
    /// </summary>
    public string Address { get; }

    /// <summary>
    ///     Adds the variables that a resource of the playground receives.
    /// </summary>
    /// <param name="environment">The variables of the process.</param>
    /// <param name="resourceName">The name of the resource.</param>
    public void AddTo(IDictionary<string, string?> environment, string resourceName)
    {
        environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = Address;
        environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "http/protobuf";
        environment["OTEL_SERVICE_NAME"] = resourceName;
        environment["OTEL_BLRP_SCHEDULE_DELAY"] = "100";
    }

    /// <summary>
    ///     Waits for the records that contain a message.
    /// </summary>
    /// <param name="message">The text of the message.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous wait.
    ///     The task result contains the path of the request and its body, in which the names and the messages are readable.
    /// </returns>
    public async Task<(string Path, string Body)> ReceiveAsync(string message, CancellationToken cancellationToken)
    {
        while (true)
        {
            var context = await _listener.GetContextAsync().WaitAsync(cancellationToken);
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync(cancellationToken);
            context.Response.Close();

            if (body.Contains(message))
            {
                return (context.Request.Url!.AbsolutePath, body);
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _listener.Close();
    }

    private static int FindFreePort()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));

        return ((IPEndPoint)socket.LocalEndPoint!).Port;
    }
}
