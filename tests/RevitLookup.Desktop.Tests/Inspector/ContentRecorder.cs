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
using RevitLookup.Desktop.BottomPanel.Profiler;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Records the content of the list, the filter, the status, the details pane, and the profiler after each change of a bound property.
/// </summary>
internal sealed class ContentRecorder : IDisposable
{
    private readonly List<VisibleContent> _contents = [];
    private readonly InspectorViewModel _inspector;
    private readonly ProfilerViewModel _profiler;
    private readonly List<INotifyPropertyChanged> _sources;
    private InspectorStep _step;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ContentRecorder" /> class.
    /// </summary>
    /// <param name="inspector">The open object.</param>
    /// <param name="profiler">The open profiler.</param>
    public ContentRecorder(InspectorViewModel inspector, ProfilerViewModel profiler)
    {
        _inspector = inspector;
        _profiler = profiler;
        _step = inspector.CurrentStep!;
        _sources = [_step, inspector, inspector.Details, profiler, .. inspector.MemberList.Kinds];

        foreach (var source in _sources)
        {
            source.PropertyChanged += OnSourcePropertyChanged;
        }
    }

    /// <summary>
    ///     Gets the contents in the order of the changes.
    /// </summary>
    public IReadOnlyList<VisibleContent> Contents => _contents;

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var source in _sources)
        {
            source.PropertyChanged -= OnSourcePropertyChanged;
        }
    }

    private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        var step = _inspector.CurrentStep!;

        if (step != _step)
        {
            _step.PropertyChanged -= OnSourcePropertyChanged;
            _sources.Remove(_step);
            _step = step;
            _step.PropertyChanged += OnSourcePropertyChanged;
            _sources.Add(_step);
        }

        _contents.Add(new VisibleContent
        {
            Step = step.Target.Name,
            RowCount = step.Rows.Count,
            Status = step.Status,
            MemberCount = _inspector.MemberList.Kinds[0].Count,
            DetailsTitle = _inspector.Details.Content?.Title,
            ProfiledMemberCount = _profiler.Members.Count
        });
    }
}
