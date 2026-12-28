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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Settings.Mcp;

/// <summary>
///     Represents an AI client in the list of the page.
/// </summary>
/// <param name="client">The client.</param>
/// <param name="settings">The settings files of the clients.</param>
internal sealed partial class AiClientViewModel(AiClient client, AiClientSettings settings) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the client.
    /// </summary>
    public string Name => client.Name;

    /// <summary>
    ///     Gets the path of the settings file.
    /// </summary>
    public string SettingsPath => client.SettingsPath;

    /// <summary>
    ///     Gets the text that a person can add to the settings file.
    /// </summary>
    public string Configuration => client.Format.Write("", ServerEntry.Installed);

    /// <summary>
    ///     Gets a value indicating whether the client is on this computer.
    /// </summary>
    public bool IsInstalled => Path.Exists(client.InstallationPath);

    /// <summary>
    ///     Gets the state of the client.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateIcon), nameof(IsConfigured), nameof(HasProblem))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial AiClientState State { get; private set; }

    /// <summary>
    ///     Gets the failure of the last operation, or <see langword="null" /> after a success.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateIcon), nameof(IsConfigured), nameof(HasProblem))]
    public partial string? FailureText { get; private set; }

    /// <summary>
    ///     Gets the text of the state.
    /// </summary>
    public string StateText => FailureText ?? State switch
    {
        AiClientState.Configured => "Configured",
        AiClientState.Outdated => "Configured, but the path of the server changed. Configure it again.",
        _ => "Not configured"
    };

    /// <summary>
    ///     Gets the icon of the state.
    /// </summary>
    public Symbol StateIcon => HasProblem ? Symbol.ErrorCircle : IsConfigured ? Symbol.CheckmarkCircle : Symbol.Prohibited;

    /// <summary>
    ///     Gets a value indicating whether the client starts the installed server.
    /// </summary>
    public bool IsConfigured => FailureText is null && State is AiClientState.Configured;

    /// <summary>
    ///     Gets a value indicating whether the client requires an action of the user.
    /// </summary>
    public bool HasProblem => FailureText is not null || State is AiClientState.Outdated;

    private bool CanRemove => State is not AiClientState.NotConfigured;

    /// <summary>
    ///     Reads the state from the settings file.
    /// </summary>
    public void Refresh()
    {
        Run(static _ => { });
    }

    [RelayCommand]
    private void Configure()
    {
        Run(settings.Configure);
    }

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove()
    {
        Run(settings.Remove);
    }

    private void Run(Action<AiClient> action)
    {
        try
        {
            action(client);
            State = settings.Read(client);
            FailureText = null;
        }
        catch (AiClientException exception)
        {
            FailureText = exception.Message;
        }
    }
}
