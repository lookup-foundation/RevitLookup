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
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Sections.Settings.Mcp;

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
    ///     Gets the text that a person can paste into the settings file.
    /// </summary>
    public string Configuration => client.Format.Write(string.Empty, settings.Entry);

    /// <summary>
    ///     Gets a value indicating whether the client is on this computer.
    /// </summary>
    public bool IsInstalled => client.IsInstalled;

    /// <summary>
    ///     Gets the state of the client.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateIcon), nameof(IsConfigured), nameof(IsOutdated), nameof(CanConfigure))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial AiClientState State { get; private set; }

    /// <summary>
    ///     Gets the failure of the last operation, or <see langword="null" /> after a success.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateIcon), nameof(IsConfigured), nameof(IsOutdated), nameof(HasFileError), nameof(CanConfigure))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial string? FailureText { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the client uses the new entry only after a restart.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial bool IsRestartRequired { get; private set; }

    /// <summary>
    ///     Gets the text of the state.
    /// </summary>
    public string StateText => FailureText ?? State switch
    {
        AiClientState.Configured when IsRestartRequired => "Configured. Restart the client to apply the changes.",
        AiClientState.Configured => "Configured",
        AiClientState.Outdated => "Outdated configuration",
        _ => "Not configured"
    };

    /// <summary>
    ///     Gets the icon of the state.
    /// </summary>
    public Symbol StateIcon => HasFileError ? Symbol.ErrorCircle : IsOutdated ? Symbol.Warning : IsConfigured ? Symbol.CheckmarkCircle : Symbol.CircleHint;

    /// <summary>
    ///     Gets a value indicating whether the client starts the server with the entry of the page.
    /// </summary>
    public bool IsConfigured => FailureText is null && State is AiClientState.Configured;

    /// <summary>
    ///     Gets a value indicating whether the client starts another program than the entry of the page.
    /// </summary>
    public bool IsOutdated => FailureText is null && State is AiClientState.Outdated;

    /// <summary>
    ///     Gets a value indicating whether the user corrects the settings file before the next change.
    /// </summary>
    public bool HasFileError => FailureText is not null;

    /// <summary>
    ///     Gets a value indicating whether the client requires a new entry.
    /// </summary>
    public bool CanConfigure => !HasFileError && State is not AiClientState.Configured;

    private bool CanRemove => !HasFileError && State is not AiClientState.NotConfigured;

    /// <summary>
    ///     Reads the state for a page that the user opens.
    /// </summary>
    public void Open()
    {
        IsRestartRequired = false;
        Refresh();
    }

    /// <summary>
    ///     Reads the state from the settings file.
    /// </summary>
    public void Refresh()
    {
        Run(static _ => { });
    }

    /// <summary>
    ///     Finds the folder of the settings file.
    /// </summary>
    /// <returns>The folder, or its nearest parent that exists.</returns>
    public DirectoryInfo FindSettingsFolder()
    {
        var folder = new FileInfo(SettingsPath).Directory!;
        while (!folder.Exists)
        {
            folder = folder.Parent!;
        }

        return folder;
    }

    [RelayCommand]
    private void Configure()
    {
        Run(settings.Configure);
        IsRestartRequired = client.IsRestartRequired && IsConfigured;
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
