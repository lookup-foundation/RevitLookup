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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the description of the selected member or, without a selection, of the open object.
/// </summary>
/// <remarks>The pane shows the data of the list at once. It requests the rest only if a person selects no other row within <see cref="RequestDelay" />.</remarks>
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

    /// <summary>
    ///     The time in which the pane shows the previous object while Revit reads the next one.
    /// </summary>
    /// <remarks>The bars in place of the unread values appear after the same time.</remarks>
    public static readonly TimeSpan ClearDelay = TimeSpan.FromMilliseconds(300);

    private readonly DetailsReader _detailsReader;
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly GeometryOptions _geometryOptions;
    private readonly ILogger<DetailsViewModel> _logger;
    private readonly ObjectReader _objectReader;
    private readonly SettingsFile<DetailsSettings> _settings;
    private readonly TimeProvider _timeProvider;
    private (DetailsSubject Subject, DetailsSupplement Supplement)? _preparedData;
    private InspectorRow? _row;
    private InspectorStep? _step;
    private (DetailsSubject Subject, DetailsSupplement? Supplement)? _shownData;
    private DetailsSubject? _subject;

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
    ///     Gets the <see cref="Pictures.Picture" />, the <see cref="ShapeViewModel" /> of a geometry that Revit can draw, or <see langword="null" />.
    /// </summary>
    /// <remarks>The picture of the previous row is visible until Revit returns the data of the next one, but not longer than <see cref="ClearDelay" />.</remarks>
    [ObservableProperty]
    public partial object? Picture { get; private set; }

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
        get => _settings.Current.IsVisible;
        set => _settings.Update(_ => new DetailsSettings { IsVisible = value });
    }

    /// <summary>
    ///     Reads the data of a step for the next call of <see cref="Show(InspectorStep)" />.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public async Task PrepareAsync(InspectorStep step, CancellationToken cancellationToken)
    {
        if (IsVisible && CreateSubject(step, row: null) is { HasUnreadData: true } subject)
        {
            _preparedData = (subject, await ReadSupplementAsync(subject, row: null, cancellationToken));
        }
    }

    /// <summary>
    ///     Describes another step.
    /// </summary>
    /// <param name="step">The open step, or <see langword="null" /> if the window has no object.</param>
    public void Show(InspectorStep? step)
    {
        _step?.PropertyChanged -= OnStepPropertyChanged;
        _step = step;
        _step?.PropertyChanged += OnStepPropertyChanged;

        FollowRow();
        Update();
        _preparedData = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _generalSettings.Changed -= OnGeneralSettingsChanged;
        Show(null);
        (Picture as IDisposable)?.Dispose();
        ClearPictureCommand.Cancel();
        RunActionCommand.Cancel();
        OpenMaterialCommand.Cancel();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReadAsync(DetailsSubject subject, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(RequestDelay, _timeProvider, cancellationToken);
            Show(subject, await ReadSupplementAsync(subject, _row, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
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

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ClearPictureAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(ClearDelay, _timeProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        ShowPicture();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ClearAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(ClearDelay, _timeProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        Clear();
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
            ActionFailure = step == _step ? exception.Message : null;
        }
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

    private void Update()
    {
        if (!IsVisible)
        {
            return;
        }

        var source = (object?)_row ?? _step;
        var subject = _step is null ? null : CreateSubject(_step, _row);

        if (subject is not null)
        {
            Failures = source is MembersStep membersStep ? membersStep.Failures : [];
        }

        if (subject == _subject && source == Source)
        {
            return;
        }

        _subject = subject;
        ReadCommand.Cancel();

        switch (subject)
        {
            case null when Content is null || ClearCommand.IsRunning && _step is { Failure: null }:
                break;
            case null when _step is { Failure: null, IsDelayed: false }:
                ClearCommand.Execute(null);
                break;
            case null:
                Clear();
                break;
            case not null when _preparedData is var (preparedSubject, supplement) && subject == preparedSubject:
                Show(subject, supplement);
                break;
            case { HasUnreadData: true }:
                // The previous picture of the same row is visible until Revit returns the current one
                if (source != Source)
                {
                    Show(subject, supplement: null);
                }

                ReadCommand.Execute(subject);
                break;
            default:
                Show(subject, DetailsSupplement.Empty);
                break;
        }
    }

    private static DetailsSubject? CreateSubject(InspectorStep step, InspectorRow? row)
    {
        return (row, step) switch
        {
            (_, { Failure: not null }) => null,
            (MemberRow member, MembersStep { Target: ObjectTarget target }) => new MemberSubject { ObjectId = target.ObjectId, Member = member.Member, Declaration = member.Declaration, PreviousText = member.PreviousText, HasCutText = member.HasCutText },
            (ItemRow { Item: { } item }, _) => new ObjectSubject { Object = item, IsListItem = true },
            (null, MembersStep { InspectedObject: { } inspectedObject }) => new ObjectSubject { Object = inspectedObject },
            (null, { Target: CollectionTarget target }) => new CollectionSubject(target),
            (null, { Target: SelectionTarget target }) => new SelectionSubject(target),
            _ => null
        };
    }

    private void Show(DetailsSubject subject, DetailsSupplement? supplement)
    {
        ClearCommand.Cancel();
        Source = (object?)_row ?? _step;
        ActionFailure = null;
        _shownData = (subject, supplement);
        Content = DetailsContent.Create(subject, supplement, _generalSettings.Current.DecimalDigitCount);
    }

    private void Clear()
    {
        ClearCommand.Cancel();
        Source = null;
        ActionFailure = null;
        _shownData = null;
        Content = null;
        Failures = [];
    }

    private void FollowRow()
    {
        _row?.PropertyChanged -= OnRowPropertyChanged;
        _row = _step?.SelectedRow is MemberRow or ItemRow ? _step.SelectedRow : null;
        _row?.PropertyChanged += OnRowPropertyChanged;
    }

    partial void OnContentChanged(DetailsContent? value)
    {
        if (Picture is not null && value is { Picture: null or PendingPicture } && _shownData is { Supplement: null })
        {
            if (ClearPictureCommand is { IsRunning: false } or { IsCancellationRequested: true })
            {
                ClearPictureCommand.Execute(null);
            }
        }
        else
        {
            ShowPicture();
        }
    }

    partial void OnPictureChanged(object? oldValue, object? newValue)
    {
        (oldValue as IDisposable)?.Dispose();
    }

    private void ShowPicture()
    {
        ClearPictureCommand.Cancel();
        Picture = Content?.Picture is ShapePicture picture && _geometryOptions.Find(picture.Kind) is { } options ? new ShapeViewModel(picture, options, Shapes, _logger) : Content?.Picture;
    }

    partial void OnIsVisibleChanged(bool value)
    {
        if (value)
        {
            Update();
            return;
        }

        // The next opening of the pane repeats a request that the closing cancels
        if (ReadCommand.IsRunning)
        {
            ReadCommand.Cancel();
            _subject = null;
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
            case nameof(InspectorStep.Failure) or nameof(InspectorStep.Target) or nameof(MembersStep.InspectedObject) or nameof(MembersStep.Failures):
                Update();
                break;
        }
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MemberRow.Member) or nameof(MemberRow.PreviousText) or nameof(ItemRow.Content))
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
        if (_shownData is var (subject, supplement))
        {
            Content = DetailsContent.Create(subject, supplement, _generalSettings.Current.DecimalDigitCount);
        }
    }

    [LoggerMessage(LogLevel.Warning, "A request of the details failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}
