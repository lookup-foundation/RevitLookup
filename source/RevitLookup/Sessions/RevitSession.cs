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

using System.IO;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Sessions;

/// <summary>
///     Represents the versions, the language, the theme, and the open documents of this Revit.
/// </summary>
/// <remarks>The events of Revit update the state on the Revit thread. A handshake reads it on another thread without a wait for Revit.</remarks>
internal sealed class RevitSession : ISession
{
    private readonly Dictionary<int, string> _closingDocuments = [];
    private readonly string _language;
    private readonly List<(string Id, Document Document)> _openDocuments = [];
    private readonly string _revitVersion;

    private int _lastDocumentNumber;
    private volatile SessionState _state;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitSession" /> class.
    /// </summary>
    /// <param name="application">The application that opens the documents.</param>
    /// <remarks>The add-in creates the session when Revit starts, before the first document opens.</remarks>
    public RevitSession(UIControlledApplication application)
    {
        var controlledApplication = application.ControlledApplication;

        _revitVersion = controlledApplication.VersionNumber;
        _language = GetLanguageTag(controlledApplication.Language);
        _state = CreateState();

        controlledApplication.DocumentCreated += (_, eventArgs) => AddDocument(eventArgs.Document, eventArgs.Status);
        controlledApplication.DocumentOpened += (_, eventArgs) => AddDocument(eventArgs.Document, eventArgs.Status);
        controlledApplication.DocumentSavedAs += (_, _) => UpdateState();
        controlledApplication.DocumentClosing += OnApplicationDocumentClosing;
        controlledApplication.DocumentClosed += OnApplicationDocumentClosed;
#if REVIT2024_OR_GREATER
        application.ThemeChanged += (_, _) => UpdateState();
#endif
    }

    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged;

    // TODO: Raise the event when the commands on the ribbon open the window
    /// <inheritdoc />
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        var state = _state;

        return Task.FromResult(new InitializeResult
        {
            ProtocolVersion = ProtocolVersion.Current,
            ProductVersion = ProductVersion.Current,
            RevitVersion = _revitVersion,
            Language = _language,
            Capabilities =
            [
                RevitCapability.UserInterface,
#if REVIT2024_OR_GREATER
                RevitCapability.Theme,
#endif
#if REVIT2023_OR_GREATER
                RevitCapability.GeometrySelection,
#endif
#if REVIT2025_OR_GREATER
                RevitCapability.Scripts
#endif
            ],
            Documents = state.Documents,
            Theme = state.Theme
        });
    }

    private void OnApplicationDocumentClosing(object? sender, DocumentClosingEventArgs eventArgs)
    {
        // The arguments of the next event contain only the identifier, because the document doesn't exist
        _closingDocuments[eventArgs.DocumentId] = _openDocuments.Find(openDocument => openDocument.Document.Equals(eventArgs.Document)).Id;
    }

    private void OnApplicationDocumentClosed(object? sender, DocumentClosedEventArgs eventArgs)
    {
        if (_closingDocuments.Remove(eventArgs.DocumentId, out var id) && eventArgs.Status is RevitAPIEventStatus.Succeeded)
        {
            _openDocuments.RemoveAll(openDocument => openDocument.Id == id);
            UpdateState();
        }
    }

    private void AddDocument(Document document, RevitAPIEventStatus status)
    {
        if (status is RevitAPIEventStatus.Succeeded)
        {
            _openDocuments.Add(($"d:{++_lastDocumentNumber}", document));
            UpdateState();
        }
    }

    private void UpdateState()
    {
        _state = CreateState();
        StateChanged?.Invoke(this, _state);
    }

    private SessionState CreateState()
    {
        return new SessionState
        {
            Documents = _openDocuments.ConvertAll(openDocument => new OpenDocument
            {
                Id = openDocument.Id,
                Name = GetName(openDocument.Document)
            }),
#if REVIT2024_OR_GREATER
            Theme = UIThemeManager.CurrentTheme is UITheme.Dark ? RevitTheme.Dark : RevitTheme.Light
#endif
        };
    }

    private static string GetName(Document document)
    {
        return document.PathName.Length > 0 ? Path.GetFileName(document.PathName) : document.Title;
    }

    private static string GetLanguageTag(LanguageType language)
    {
        return language switch
        {
            LanguageType.German => "de-DE",
            LanguageType.Spanish => "es-ES",
            LanguageType.French => "fr-FR",
            LanguageType.Italian => "it-IT",
            LanguageType.Dutch => "nl-NL",
            LanguageType.Chinese_Simplified => "zh-CN",
            LanguageType.Chinese_Traditional => "zh-TW",
            LanguageType.Japanese => "ja-JP",
            LanguageType.Korean => "ko-KR",
            LanguageType.Russian => "ru-RU",
            LanguageType.Czech => "cs-CZ",
            LanguageType.Polish => "pl-PL",
            LanguageType.Hungarian => "hu-HU",
            LanguageType.Brazilian_Portuguese => "pt-BR",
            LanguageType.English_GB => "en-GB",
            _ => "en-US"
        };
    }
}
