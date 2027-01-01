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

using RevitLookup.Contracts.Updates;

namespace RevitLookup.Testing.Updates;

/// <summary>
///     Reports the states of the test and records the commands of the window.
/// </summary>
internal sealed class FakeUpdates : IUpdates
{
    private readonly List<string> _commands = [];
    private UpdateState _state = new() { Stage = UpdateStage.Checking };

    /// <inheritdoc />
    public event EventHandler<UpdateState>? StateChanged;

    /// <summary>
    ///     Gets the names of the received commands.
    /// </summary>
    public IReadOnlyList<string> Commands => _commands;

    /// <summary>
    ///     Gets or sets a value indicating whether each request fails.
    /// </summary>
    public bool IsDisconnected { get; set; }

    /// <summary>
    ///     Changes the state.
    /// </summary>
    /// <param name="state">The new state.</param>
    public void Report(UpdateState state)
    {
        _state = state;
        StateChanged?.Invoke(this, state);
    }

    /// <inheritdoc />
    public Task<UpdateState> GetStateAsync(CancellationToken cancellationToken)
    {
        return IsDisconnected ? Task.FromException<UpdateState>(new TimeoutException()) : Task.FromResult(_state);
    }

    /// <inheritdoc />
    public Task CheckAsync(CancellationToken cancellationToken)
    {
        return RecordAsync("Check");
    }

    /// <inheritdoc />
    public Task DownloadAsync(CancellationToken cancellationToken)
    {
        return RecordAsync("Download");
    }

    /// <inheritdoc />
    public Task InstallAsync(CancellationToken cancellationToken)
    {
        return RecordAsync("Install");
    }

    /// <inheritdoc />
    public Task CancelAsync(CancellationToken cancellationToken)
    {
        return RecordAsync("Cancel");
    }

    private Task RecordAsync(string command)
    {
        if (IsDisconnected)
        {
            return Task.FromException(new TimeoutException());
        }

        _commands.Add(command);

        return Task.CompletedTask;
    }
}
