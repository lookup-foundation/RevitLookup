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
///     Represents the options of <see cref="MemberEvaluationView" />.
/// </summary>
internal sealed partial class MemberEvaluationPageViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The width where the longest text of a field fits.
    /// </summary>
    public const double MaximumWidth = 304;

    private readonly EmulatedInspector _inspector;
    private readonly IReadOnlyDictionary<string, string> _paths;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberEvaluationPageViewModel" /> class.
    /// </summary>
    /// <param name="desktop">The emulated Revit with the objects.</param>
    /// <param name="inspector">The members of an object.</param>
    public MemberEvaluationPageViewModel(EmulatedDesktop desktop, EmulatedInspector inspector)
    {
        _inspector = inspector;
        _inspector.PropertyChanged += OnInspectorPropertyChanged;

        var document = desktop.Addin.Revit.Session.Document!;
        _paths = new Dictionary<string, string>
        {
            ["Autodesk.Revit.DB.Wall"] = $"{document.Walls[0].Id}",
            ["Autodesk.Revit.DB.Document"] = "Document",
            ["Autodesk.Revit.DB.Level"] = $"{document.GetElements("Levels")[0].Id}",
            ["Autodesk.Revit.DB.Architecture.Room"] = $"{document.GetElements("Rooms")[0].Id}",
            ["Autodesk.Revit.UI.UIApplication"] = "UIApplication"
        };
    }

    /// <summary>
    ///     Gets the classes of the objects.
    /// </summary>
    public IReadOnlyList<string> Types => [.. _paths.Keys];

    /// <summary>
    ///     Gets or sets the class whose members the page lists.
    /// </summary>
    [ObservableProperty]
    public partial string Type { get; set; } = "Autodesk.Revit.DB.Wall";

    /// <summary>
    ///     Gets the members that a person evaluates.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<MemberRow> Members { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the member whose call the page shows.
    /// </summary>
    [ObservableProperty]
    public partial MemberRow? Member { get; set; }

    /// <summary>
    ///     Gets or sets the width of the call.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = ExampleWidth.DefaultDetails;

    /// <summary>
    ///     Gets the XAML of the call with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("calls:MemberEvaluationView", [("Width", $"{Width}"), ("DataContext", "{Binding Member.Call}")]);

    /// <inheritdoc />
    public void Dispose()
    {
        _inspector.PropertyChanged -= OnInspectorPropertyChanged;
    }

    partial void OnTypeChanged(string value)
    {
        LoadCommand.Execute(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task LoadAsync(CancellationToken cancellationToken)
    {
        return _inspector.OpenAsync(_paths[Type], cancellationToken);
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
