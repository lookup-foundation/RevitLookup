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
using LookupFoundation.UI.Avalonia.Playground.Markup;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Trees;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="TreeSearchBox" />.
/// </summary>
/// <param name="desktop">The services of the window with the elements of the model.</param>
internal sealed partial class TreeSearchPageViewModel(PageDesktop desktop) : ObservableObject, IDisposable
{
    private IServiceScope? _scope;

    /// <summary>
    ///     Gets the XAML of the search.
    /// </summary>
    public static string Xaml { get; } = XamlSnippet.WriteElement("trees:TreeSearchBox", [("DataContext", "{Binding Explorer}"), ("Tree", "{Binding #Tree}")]);

    /// <summary>
    ///     Gets the tree with its search, or <see langword="null" /> until the connection to Revit.
    /// </summary>
    [ObservableProperty]
    public partial ExplorerViewModel? Explorer { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _scope?.Dispose();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await desktop.ConnectAsync();

        _scope ??= desktop.Services.CreateScope();
        Explorer ??= _scope.ServiceProvider.GetRequiredKeyedService<ExplorerViewModel>(Section.Model);
    }
}
