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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Inspector.Calls;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the methods whose fields a <see cref="MemberEvaluationView" /> shows.
/// </summary>
internal sealed partial class MemberEvaluationPageViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The path of the emulated object whose methods have parameters of different types.
    /// </summary>
    private const string SamplePath = "Samples[\"Sample 1\"]";

    private readonly EmulatedInspector _inspector;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberEvaluationPageViewModel" /> class.
    /// </summary>
    /// <param name="inspector">The members of the object.</param>
    public MemberEvaluationPageViewModel(EmulatedInspector inspector)
    {
        _inspector = inspector;
        _inspector.PropertyChanged += OnInspectorPropertyChanged;
    }

    /// <summary>
    ///     Gets the XAML of the evaluation.
    /// </summary>
    public static string Xaml { get; } = XamlSnippet.WriteElement("calls:MemberEvaluationView", [("DataContext", "{Binding Member.Call}")]);

    /// <summary>
    ///     Gets the methods that a person evaluates, from the one with the most parameters to the ones without parameters.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<MemberRow> Members { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the method that the page evaluates.
    /// </summary>
    [ObservableProperty]
    public partial MemberRow? Member { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _inspector.PropertyChanged -= OnInspectorPropertyChanged;
    }

    [RelayCommand]
    private Task LoadAsync(CancellationToken cancellationToken)
    {
        return _inspector.OpenAsync(SamplePath, cancellationToken);
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is not nameof(EmulatedInspector.Rows))
        {
            return;
        }

        // Revit returns the parameters of the members after their names
        var chosenMember = Member == Members.FirstOrDefault() ? null : Member;
        Members = [.. _inspector.Rows.OfType<MemberRow>().Where(static member => member.Call is not null).OrderByDescending(static member => member.Call!.Arguments.Count)];
        Member = Members.Contains(chosenMember) ? chosenMember : Members.FirstOrDefault();
    }
}
