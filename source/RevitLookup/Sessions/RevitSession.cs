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

using System.Diagnostics;
using System.IO;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Sessions;

/// <summary>
///     Represents the versions, the language, the theme, and the open documents of this Revit.
/// </summary>
/// <remarks>The events of Revit update the state on the Revit thread. A handshake reads it on another thread without a wait for Revit.</remarks>
internal sealed class RevitSession : ISession
{
    private readonly Dictionary<int, string> _closingDocuments = [];
    private readonly string _language;
    private readonly List<(string Id, Document Document)> _nestedDocuments = [];
    private readonly List<(string Id, Document Document)> _openDocuments = [];
    private readonly RevitQueue _queue;
    private readonly string? _revitBuild;
    private readonly string _revitVersion;
    private readonly RevitUnits _units;

    private int _lastDocumentNumber;
    private volatile SessionState _state;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitSession" /> class.
    /// </summary>
    /// <param name="application">The application that opens the documents.</param>
    /// <param name="queue">The queue that reports the reason for the wait of the requests.</param>
    /// <param name="units">The units of the quantities in the responses.</param>
    /// <remarks>The add-in creates the session when Revit starts, before the first document opens.</remarks>
    public RevitSession(UIControlledApplication application, RevitQueue queue, RevitUnits units)
    {
        var controlledApplication = application.ControlledApplication;

        _queue = queue;
        _units = units;
        _revitVersion = controlledApplication.VersionNumber;
        _revitBuild = GetRevitBuild();
        _language = GetLanguageTag(controlledApplication.Language);
        _state = ReadState();

        controlledApplication.DocumentCreated += (_, eventArgs) => AddDocument(eventArgs.Document, eventArgs.Status);
        controlledApplication.DocumentOpened += (_, eventArgs) => AddDocument(eventArgs.Document, eventArgs.Status);
        controlledApplication.DocumentSavedAs += (_, _) => UpdateState();
        controlledApplication.DocumentChanged += OnApplicationDocumentChanged;
        controlledApplication.DocumentClosing += OnApplicationDocumentClosing;
        controlledApplication.DocumentClosed += OnApplicationDocumentClosed;
        application.ViewActivated += OnApplicationViewActivated;
#if REVIT2024_OR_GREATER
        application.ThemeChanged += (_, _) => UpdateState();
#endif
        queue.WaitReasonChanged += (_, _) => RaiseStateChanged();
    }

    /// <inheritdoc />
    /// <remarks>The Revit thread or the thread pool raises the event.</remarks>
    public event EventHandler<SessionState>? StateChanged;

    /// <inheritdoc />
    /// <remarks>The Revit thread raises the event.</remarks>
    public event EventHandler<OpenDocument>? UnitsChanged;

    /// <inheritdoc />
    /// <remarks>Only <see cref="WindowSession{TDocument}" /> raises the event, because the identifiers of open objects belong to one connection.</remarks>
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add { }
        remove { }
    }

    /// <summary>
    ///     An event that is raised after a document closed.
    /// </summary>
    /// <remarks>The Revit thread raises the event.</remarks>
    public event EventHandler? DocumentClosed;

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        var state = _state;

        return Task.FromResult(new InitializeResult
        {
            ProtocolVersion = ProtocolVersion.Current,
            ProductVersion = ProductVersion.Current,
            RevitVersion = _revitVersion,
            RevitBuild = _revitBuild,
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
            Theme = state.Theme,
            BackgroundColor = state.BackgroundColor
        });
    }

    /// <summary>
    ///     Returns the name of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The name of the file, or the title of a document without a file.</returns>
    public static string GetName(Document document)
    {
        return document.PathName.Length > 0 ? Path.GetFileName(document.PathName) : document.Title;
    }

    /// <summary>
    ///     Returns the open documents in the order of their opening.
    /// </summary>
    /// <returns>The documents without the ones that another document links.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public IReadOnlyList<Document> GetOpenDocuments()
    {
        return [.._openDocuments.Select(static openDocument => openDocument.Document).Where(static document => document is { IsValidObject: true, IsLinked: false })];
    }

    /// <summary>
    ///     Finds an open document.
    /// </summary>
    /// <param name="documentId">The identifier of the document.</param>
    /// <returns>The document, or <see langword="null" /> if no open document has the identifier.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public Document? FindDocument(string documentId)
    {
        return _openDocuments
            .Concat(_nestedDocuments)
            .FirstOrDefault(openDocument => openDocument.Id == documentId && openDocument.Document.IsValidObject)
            .Document;
    }

    /// <summary>
    ///     Returns the identifier of a document.
    /// </summary>
    /// <param name="document">An open document, or a document that another one links or edits.</param>
    /// <returns>The identifier, which doesn't change until the document closes.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public string GetDocumentId(Document document)
    {
        var id = _openDocuments
            .Concat(_nestedDocuments)
            .FirstOrDefault(openDocument => openDocument.Document.IsValidObject && openDocument.Document.Equals(document))
            .Id;

        if (id is null)
        {
            id = $"d:{++_lastDocumentNumber}";
            _nestedDocuments.Add((id, document));
        }

        return id;
    }

    private void OnApplicationDocumentChanged(object? sender, DocumentChangedEventArgs eventArgs)
    {
        var document = eventArgs.GetDocument();

        if (_units.Update(document))
        {
            UnitsChanged?.Invoke(this, CreateDocument(GetDocumentId(document), document));
        }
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
            _nestedDocuments.RemoveAll(static nestedDocument => !nestedDocument.Document.IsValidObject);
            UpdateState();
            DocumentClosed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnApplicationViewActivated(object? sender, ViewActivatedEventArgs eventArgs)
    {
        var state = ReadState();

        // Revit also raises the event for another view of the same document, and it raises none for a change of the background in its options
        if (state.BackgroundColor != _state.BackgroundColor || !state.Documents.SequenceEqual(_state.Documents))
        {
            UpdateState();
        }
    }

    private void AddDocument(Document document, RevitAPIEventStatus status)
    {
        if (status is RevitAPIEventStatus.Succeeded)
        {
            // A nested document already has an identifier when the person opens it
            var id = GetDocumentId(document);
            _nestedDocuments.RemoveAll(nestedDocument => nestedDocument.Id == id);
            _openDocuments.Add((id, document));
            UpdateState();
        }
    }

    private void UpdateState()
    {
        _state = ReadState();
        RaiseStateChanged();
    }

    /// <summary>
    ///     Raises <see cref="StateChanged" /> with the last state and the wait of the queue.
    /// </summary>
    /// <remarks>Any thread can call the method, because it doesn't call the Revit API.</remarks>
    private void RaiseStateChanged()
    {
        SessionState state;

        // Another thread can raise a later state during the call, so the last raised state is the current one
        do
        {
            state = GetCurrentState();
            StateChanged?.Invoke(this, state);
        } while (state != GetCurrentState());
    }

    private SessionState GetCurrentState()
    {
        return _state with { WaitReason = _queue.WaitReason };
    }

    /// <summary>
    ///     Reads the documents, the theme, and the background of the views from Revit.
    /// </summary>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    private SessionState ReadState()
    {
        // Since Revit 2024, the property returns the color of the current theme of the views
        using var colorOptions = ColorOptions.GetColorOptions();
        var background = colorOptions.BackgroundColor;

        return new SessionState
        {
            Documents = _openDocuments.ConvertAll(static openDocument => CreateDocument(openDocument.Id, openDocument.Document)),
#if REVIT2024_OR_GREATER
            Theme = UIThemeManager.CurrentTheme is UITheme.Dark ? RevitTheme.Dark : RevitTheme.Light,
#endif
            BackgroundColor = $"#{background.Red:X2}{background.Green:X2}{background.Blue:X2}"
        };
    }

    private static string? GetRevitBuild()
    {
        using var process = Process.GetCurrentProcess();

        return process.MainModule?.FileVersionInfo.FileVersion;
    }

    private static OpenDocument CreateDocument(string id, Document document)
    {
        return new OpenDocument { Id = id, Name = GetName(document), IsActive = document.Equals(RevitContext.ActiveDocument) };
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
