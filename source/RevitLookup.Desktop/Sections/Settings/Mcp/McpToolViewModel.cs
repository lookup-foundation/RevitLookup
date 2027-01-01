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
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Sections.Settings.Mcp;

/// <summary>
///     Represents a tool of the MCP server.
/// </summary>
/// <param name="settings">The file with the tools that are off.</param>
internal sealed partial class McpToolViewModel(McpServerSettingsFile settings) : ObservableObject
{
    private bool _isEnabled = true;

    /// <summary>
    ///     Gets or initializes the name of the tool.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the icon of the action.
    /// </summary>
    public required Symbol Icon { get; init; }

    /// <summary>
    ///     Gets or initializes the action of the tool.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the tool changes the model.
    /// </summary>
    public bool CanChangeModel { get; init; }

    /// <summary>
    ///     Gets or sets a value indicating whether an AI client can use the tool.
    /// </summary>
    /// <remarks>If the file can't change, the property returns to the previous value and <see cref="FailureText" /> states the reason.</remarks>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (!SetProperty(ref _isEnabled, value))
            {
                return;
            }

            try
            {
                settings.SetEnabled(Name, value);
                FailureText = null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The switch returns only after a notification with another value
                SetProperty(ref _isEnabled, !value);
                FailureText = AiClientSettings.DescribeFailure(exception);
            }
        }
    }

    /// <summary>
    ///     Gets the reason of the last failed change, or <see langword="null" /> after a successful one.
    /// </summary>
    [ObservableProperty]
    public partial string? FailureText { get; private set; }

    /// <summary>
    ///     Applies the state of the file.
    /// </summary>
    /// <param name="disabledTools">The names of the tools that are off.</param>
    public void Refresh(IReadOnlyList<string> disabledTools)
    {
        SetProperty(ref _isEnabled, !disabledTools.Contains(Name), nameof(IsEnabled));
        FailureText = null;
    }
}
