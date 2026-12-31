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

using System.Text.Json;
using System.Threading.Channels;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace RevitLookup.Cli.Tests.Mcp;

/// <summary>
///     Receives the notifications of a server about a changed list of tools.
/// </summary>
internal sealed class ToolListSubscription : IAsyncDisposable
{
    private const string FirstVersionWithSubscriptions = "2026-07-28";

    private readonly Channel<JsonRpcNotification> _notifications = System.Threading.Channels.Channel.CreateUnbounded<JsonRpcNotification>();
    private readonly List<IAsyncDisposable> _registrations = [];
    private readonly CancellationTokenSource _stop = new();
    private Task _request = Task.CompletedTask;

    /// <summary>
    ///     Subscribes to the notifications.
    /// </summary>
    /// <param name="client">The connected client.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous subscribe operation.
    ///     The task result contains the subscription.
    /// </returns>
    /// <remarks>Only a client with a revision of the protocol since 2026-07-28 sends a request for the notifications.</remarks>
    public static async Task<ToolListSubscription> CreateAsync(McpClient client, CancellationToken cancellationToken)
    {
        var subscription = new ToolListSubscription();
        subscription.Register(client, NotificationMethods.ToolListChangedNotification);

        if (string.CompareOrdinal(client.NegotiatedProtocolVersion, FirstVersionWithSubscriptions) >= 0)
        {
            subscription.Register(client, NotificationMethods.SubscriptionsAcknowledgedNotification);
            subscription._request = client.SendRequestAsync(new JsonRpcRequest
            {
                Method = RequestMethods.SubscriptionsListen,
                Params = JsonSerializer.SerializeToNode(new SubscriptionsListenRequestParams { Notifications = new SubscriptionsListenNotifications { ToolsListChanged = true } }, McpJsonUtilities.DefaultOptions)
            }, subscription._stop.Token);
            await subscription.WaitAsync(cancellationToken);
        }

        return subscription;
    }

    /// <summary>
    ///     Waits for the next notification.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous wait.</returns>
    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        await _notifications.Reader.ReadAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _request.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();

        foreach (var registration in _registrations)
        {
            await registration.DisposeAsync();
        }
    }

    private void Register(McpClient client, string method)
    {
        _registrations.Add(client.RegisterNotificationHandler(method, (notification, _) =>
        {
            _notifications.Writer.TryWrite(notification);

            return ValueTask.CompletedTask;
        }));
    }
}
