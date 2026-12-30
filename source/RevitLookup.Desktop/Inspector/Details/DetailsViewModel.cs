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

using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Calls;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the description of the selected member or, without a selection, of the open object.
/// </summary>
/// <remarks>
///     The pane shows the previous description until the next one is complete, but at most during <see cref="InspectorViewModel.ReplacementDelay" />.
///     It requests the data that the list doesn't contain only if a person selects no other row within <see cref="RequestDelay" />.
/// </remarks>
internal sealed partial class DetailsViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The time between the selection of a row and the request of its data.
    /// </summary>
    /// <remarks>
    ///     The time is longer than the pause between two repetitions of a pressed key, which is about <see href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfow">33 milliseconds</see> at the fastest setting of Windows.
    ///     It is half of the <see href="https://web.dev/articles/rail">100 milliseconds</see> in which a person perceives a response as immediate.
    /// </remarks>
    public static readonly TimeSpan RequestDelay = TimeSpan.FromMilliseconds(50);

    private readonly ConditionalWeakTable<InspectorStep, DetailsDescription> _descriptions = [];
    private readonly DetailsReader _detailsReader;
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly GeometryOptions _geometryOptions;
    private readonly ILogger<DetailsViewModel> _logger;
    private readonly ObjectReader _objectReader;
    private readonly SettingsFile<DetailsSettings> _settings;
    private readonly TimeProvider _timeProvider;
    private readonly UpdateThrottle _updates;
    private int _lastLayerCount;
    private DetailsDescription? _nextDescription;
    private Preparation? _preparation;
    private InspectorRow? _row;
    private InspectorStep? _step;
    private int _unitsRevision;
    private DetailsDescription? _visibleDescription;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DetailsViewModel" /> class.
    /// </summary>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="settings">The choice of a person for the pane.</param>
    /// <param name="generalSettings">The settings with the number of digits.</param>
    /// <param name="shapes">The shapes in the views of Revit.</param>
    /// <param name="geometryOptions">The looks of the shapes.</param>
    /// <param name="timeProvider">The clock of the delays.</param>
    /// <param name="logger">The logger of the failures.</param>
    public DetailsViewModel(ObjectReader objectReader, SettingsFile<DetailsSettings> settings, SettingsFile<GeneralSettings> generalSettings, DrawnShapes shapes, GeometryOptions geometryOptions, TimeProvider timeProvider, ILogger<DetailsViewModel> logger)
    {
        _detailsReader = new DetailsReader(objectReader);
        _objectReader = objectReader;
        _settings = settings;
        _generalSettings = generalSettings;
        _geometryOptions = geometryOptions;
        _timeProvider = timeProvider;
        _logger = logger;
        _updates = new UpdateThrottle(timeProvider, ShowNextDescription);
        Shapes = shapes;

        settings.Changed += OnSettingsChanged;
        generalSettings.Changed += OnGeneralSettingsChanged;
    }

    /// <summary>
    ///     Gets the row or the step that <see cref="Content" /> describes, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial object? Source { get; private set; }

    /// <summary>
    ///     Gets the texts and the picture, or <see langword="null" /> if no object is open.
    /// </summary>
    [ObservableProperty]
    public partial DetailsContent? Content { get; private set; }

    /// <summary>
    ///     Gets the <see cref="Pictures.Picture" />, the <see cref="GeometryPreviewViewModel" /> of a geometry that Revit can draw, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial object? Picture { get; private set; }

    /// <summary>
    ///     Gets the arguments and the transaction of the selected member, or <see langword="null" /> if Revit reads the member itself.
    /// </summary>
    [ObservableProperty]
    public partial MemberCall? Call { get; private set; }

    /// <summary>
    ///     Gets the shapes in the views of Revit.
    /// </summary>
    public DrawnShapes Shapes { get; }

    /// <summary>
    ///     Gets the members of the open object that threw an exception.
    /// </summary>
    /// <remarks>The list is empty while a member is selected.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<MemberRow> Failures { get; private set; } = [];

    /// <summary>
    ///     Gets the message of a command that failed, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? ActionFailure { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the window shows the pane.
    /// </summary>
    /// <remarks>A hidden pane sends no requests.</remarks>
    [ObservableProperty]
    public partial bool IsVisible { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a person wants to see the pane in a window that is wide enough for it.
    /// </summary>
    /// <remarks>The choice applies to all windows and to the next start.</remarks>
    public bool IsVisibleInWideWindow
    {
        get => HasWideContent ? _settings.Current.IsVisibleForWideContent : _settings.Current.IsVisible;
        set => _settings.Update(settings => HasWideContent ? settings with { IsVisibleForWideContent = value } : settings with { IsVisible = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the window shows a table or charts, which require the width of the pane.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisibleInWideWindow))]
    public partial bool HasWideContent { get; set; }

    /// <summary>
    ///     Reads the data of a step for the next call of <see cref="Show(InspectorStep)" />.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    /// <remarks>If the window shows the step before the response, the pane waits for the same request.</remarks>
    public async Task PrepareAsync(InspectorStep step, CancellationToken cancellationToken)
    {
        CancelPreparation();

        if (IsVisible && CreateSubject(step, row: null) is { HasUnreadData: true } subject)
        {
            var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var preparation = new Preparation(step, subject, ReadSupplementAsync(subject, row: null, cancellation.Token), cancellation);
            _preparation = preparation;
            _descriptions.AddOrUpdate(step, new DetailsDescription(step, subject, await preparation.Reading));
        }
    }

    /// <summary>
    ///     Describes another step.
    /// </summary>
    /// <param name="step">The open step, or <see langword="null" /> if the window has no object.</param>
    /// <remarks>The description of the previous step disappears at once, because the list shows the next one.</remarks>
    public void Show(InspectorStep? step)
    {
        // A person returns to the step without a second request
        if (_step is not null && _visibleDescription is { IsComplete: true } && _visibleDescription.Source == ((object?)_row ?? _step))
        {
            _descriptions.AddOrUpdate(_step, _visibleDescription);
        }

        if (_preparation?.Step != step)
        {
            CancelPreparation();
        }

        _step?.PropertyChanged -= OnStepPropertyChanged;
        _step = step;
        _step?.PropertyChanged += OnStepPropertyChanged;

        FollowRow();
        Update(canShowPrevious: false);
    }

    /// <summary>
    ///     Reads the data of the description again after a change of the units.
    /// </summary>
    /// <remarks>The previous description remains visible until the response, but at most during <see cref="InspectorViewModel.ReplacementDelay" />.</remarks>
    public void UpdateUnits()
    {
        _unitsRevision++;
        Update();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _generalSettings.Changed -= OnGeneralSettingsChanged;
        Show(null);
        _updates.Stop();
        CancelPreparation();
        ReadCommand.Cancel();
        (Picture as IDisposable)?.Dispose();
        RunActionCommand.Cancel();
        OpenMaterialCommand.Cancel();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReadAsync(DetailsDescription description, CancellationToken cancellationToken)
    {
        try
        {
            var reading = _preparation is { Cancellation.IsCancellationRequested: false } preparation && preparation.Subject == description.Subject ? preparation.Reading.WaitAsync(cancellationToken) : ReadAfterDelayAsync(description, cancellationToken);
            _nextDescription = description with { Supplement = await reading };
            _updates.Report(isComplete: true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task<DetailsSupplement> ReadAfterDelayAsync(DetailsDescription description, CancellationToken cancellationToken)
    {
        // A person can select the next row within the delay, but a change of the units applies to the same row
        if (description.Source != _visibleDescription?.Source || description.Subject!.UnitsRevision == _visibleDescription?.Subject?.UnitsRevision)
        {
            await Task.Delay(RequestDelay, _timeProvider, cancellationToken);
        }

        return await ReadSupplementAsync(description.Subject!, _row, cancellationToken);
    }

    private async Task<DetailsSupplement> ReadSupplementAsync(DetailsSubject subject, InspectorRow? row, CancellationToken cancellationToken)
    {
        DetailsSupplement supplement;

        try
        {
            supplement = row is MemberRow { HasCutText: true } member ? new DetailsSupplement { Text = await member.ReadTextAsync(cancellationToken) } : await _detailsReader.ReadAsync(subject, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRequestFailed(_logger, exception);
            supplement = DetailsSupplement.Empty;
        }
        catch (Exception)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();

        return supplement;
    }

    [RelayCommand]
    private async Task RunActionAsync(ObjectAction action, CancellationToken cancellationToken)
    {
        if (_step is not { State: not StepState.Replaced } step || Content?.ObjectId is not { } objectId)
        {
            return;
        }

        ActionFailure = null;

        try
        {
            step.OpenResult(action, await _objectReader.RunActionAsync(objectId, action.Id, cancellationToken));
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogRequestFailed(_logger, exception);
            ActionFailure = step == _step ? GetActionFailure(exception) : null;
        }
    }

    private static string GetActionFailure(Exception exception)
    {
        return exception is RemoteRpcException { DeserializedErrorData: NotFoundError } ? InspectorFailure.ObjectUnknown.Reason : exception.Message;
    }

    [RelayCommand]
    private async Task OpenMaterialAsync(LayerItem layer, CancellationToken cancellationToken)
    {
        if (_step is not { } step || layer.MaterialElement is not { } material)
        {
            return;
        }

        ActionFailure = null;

        try
        {
            step.OpenElement(await _objectReader.OpenAsync(material.ElementId.ToString(CultureInfo.InvariantCulture), material.DocumentId, cancellationToken));
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogRequestFailed(_logger, exception);
            ActionFailure = step == _step ? exception.Message : null;
        }
    }

    [RelayCommand]
    private static void Find(MemberRow member)
    {
        member.Find();
    }

    private void Update(bool canShowPrevious = true)
    {
        if (!IsVisible)
        {
            return;
        }

        var source = (object?)_row ?? _step;
        var subject = _step is null ? null : CreateSubject(_step, _row);

        if (source == Source)
        {
            Failures = GetFailures(source);
        }

        if (_nextDescription is null || source != _nextDescription.Source || subject != _nextDescription.Subject)
        {
            Describe(source, subject);
        }

        if (Content is not null && (_step is null or { Failure: not null } || !canShowPrevious && source != Source))
        {
            _updates.Update();
        }
    }

    private void Describe(object? source, DetailsSubject? subject)
    {
        ReadCommand.Cancel();

        // The preparation of the next step continues while the previous one is visible
        if (_preparation is not null && _preparation.Step == _step && _preparation.Subject != subject)
        {
            CancelPreparation();
        }

        // A complete description or the description of another row is replaced, an incomplete one is only continued
        if (_nextDescription is null or { IsComplete: true } || source != _nextDescription.Source)
        {
            _updates.Start();
        }

        _nextDescription = FindDescription(source, subject) ?? new DetailsDescription(source, subject, subject is { HasUnreadData: false } ? DetailsSupplement.Empty : null);

        _updates.Report(_nextDescription.IsComplete);

        if (_nextDescription is { Subject: not null, Supplement: null })
        {
            ReadCommand.Execute(_nextDescription);
        }
    }

    private void CancelPreparation()
    {
        _preparation?.Cancellation.Cancel();
        _preparation = null;
    }

    private DetailsDescription? FindDescription(object? source, DetailsSubject? subject)
    {
        var knownDescription = _step is not null && _descriptions.TryGetValue(_step, out var stepDescription) ? stepDescription : null;

        return new[] { _visibleDescription, knownDescription }.FirstOrDefault(description => description is { IsComplete: true } && description.Source == source && description.Subject == subject);
    }

    private DetailsSubject? CreateSubject(InspectorStep step, InspectorRow? row)
    {
        DetailsSubject? subject = (row, step) switch
        {
            (_, { Failure: not null }) => null,
            (ComparedRow comparedMember, _) => new ComparedMemberSubject(comparedMember, comparedMember.Distribution),
            (MemberRow member, MembersStep { Target: MembersTarget target }) => new MemberSubject { ObjectId = target.ObjectId, Member = member.Member, Declaration = member.Declaration, IsTransactionRequired = member.IsTransactionRequired, PreviousText = member.PreviousText, HasCutText = member.HasCutText },
            (ItemRow { Item: { } item } itemRow, _) => new ObjectSubject { Object = item, IsListItem = true, ItemName = itemRow.Kind is ItemKind.Object && item.Exception is null || item.Element is not null ? null : itemRow.Name },
            (null, MembersStep { InspectedObject: { } inspectedObject }) => new ObjectSubject { Object = inspectedObject },
            (null, ComparisonStep set) => new SetSubject(set.Overview),
            (null, { Target: CollectionTarget or ParametersTarget or ValuesTarget }) => new CollectionSubject(step.Target),
            _ => null
        };

        return subject is null ? null : subject with { UnitsRevision = _unitsRevision };
    }

    private void ShowNextDescription()
    {
        var isEmpty = Content is null;

        if (_nextDescription != _visibleDescription)
        {
            _visibleDescription = _nextDescription;
            Source = _nextDescription is { Subject: not null } ? _nextDescription.Source : null;
            Call = (Source as MemberRow)?.Call;
            Call?.UpdateDocuments();
            ActionFailure = null;
            Failures = GetFailures(Source);
            ShowContent();
        }

        if (Content is not null)
        {
            return;
        }

        if (isEmpty)
        {
            // The first content of an empty pane replaces nothing
            _updates.SkipInterval();
        }
        else
        {
            // The next complete description replaces the empty pane at once
            _updates.Start();
        }
    }

    private void ShowContent()
    {
        Content = _visibleDescription is { Subject: { } subject, Supplement: var supplement } ? DetailsContent.Create(subject, supplement, _generalSettings.Current.DecimalDigitCount) : null;
    }

    private static IReadOnlyList<MemberRow> GetFailures(object? source)
    {
        return source is MembersStep step ? step.Failures : [];
    }

    private void FollowRow()
    {
        _row?.PropertyChanged -= OnRowPropertyChanged;
        _row = _step?.SelectedRow is MemberRow or ItemRow or ComparedRow ? _step.SelectedRow : null;
        _row?.PropertyChanged += OnRowPropertyChanged;
    }

    partial void OnContentChanged(DetailsContent? value)
    {
        _lastLayerCount = (value?.Picture as LayersPicture)?.Layers.Count ?? _lastLayerCount;

        Picture = value?.Picture switch
        {
            ShapePicture picture when _geometryOptions.Find(picture.Kind) is { } options => new GeometryPreviewViewModel(picture, options, Shapes, _logger),
            // The next wall usually has the same type as the previous one
            PendingPicture { Kind: PreviewKind.CompoundStructure } picture => picture with { LayerCount = _lastLayerCount },
            var picture => picture
        };
    }

    partial void OnPictureChanged(object? oldValue, object? newValue)
    {
        (oldValue as IDisposable)?.Dispose();
    }

    partial void OnIsVisibleChanged(bool value)
    {
        if (value)
        {
            Update(canShowPrevious: false);
            return;
        }

        _updates.Stop();
        CancelPreparation();

        // The next opening of the pane repeats a request that the closing cancels
        if (ReadCommand.IsRunning)
        {
            ReadCommand.Cancel();
            _nextDescription = null;
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(InspectorStep.SelectedRow):
                FollowRow();
                Update();
                break;
            case nameof(InspectorStep.Failure) or nameof(InspectorStep.Target) or nameof(MembersStep.InspectedObject) or nameof(MembersStep.Failures) or nameof(ComparisonStep.Comparison) or nameof(ComparisonStep.Layout):
                Update();
                break;
        }
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MemberRow.Member) or nameof(MemberRow.PreviousText) or nameof(ItemRow.Content) or nameof(ComparedRow.Values))
        {
            Update();
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsVisibleInWideWindow));
    }

    private void OnGeneralSettingsChanged(object? sender, EventArgs eventArgs)
    {
        ShowContent();
    }

    [LoggerMessage(LogLevel.Warning, "A request of the details failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);

    private sealed record Preparation(InspectorStep Step, DetailsSubject Subject, Task<DetailsSupplement> Reading, CancellationTokenSource Cancellation);
}
