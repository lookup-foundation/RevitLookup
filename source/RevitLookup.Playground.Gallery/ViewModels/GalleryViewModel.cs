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

using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Navigation;
using LookupFoundation.UI.Avalonia.Playground.ViewModels;
using LookupFoundation.UI.Avalonia.Playground.Views.Pages;
using RevitLookup.Playground.Gallery.Views.Pages.Controls;
using RevitLookup.Playground.Gallery.Views.Pages.Windows;

namespace RevitLookup.Playground.Gallery.ViewModels;

/// <summary>
///     Represents the menu of the gallery, which contains the pages of the UI library and the pages of RevitLookup.
/// </summary>
/// <param name="navigationService">The <see cref="INavigationService" /> that opens the pages.</param>
internal sealed class GalleryViewModel(INavigationService navigationService) : PlaygroundViewModel(navigationService)
{
    /// <summary>
    ///     The index of the first category after the pages about the design.
    /// </summary>
    private const int CategoryIndex = 2;

    /// <inheritdoc />
    protected override List<NavigationItem> BuildMenu()
    {
        var items = base.BuildMenu();
        items.InsertRange(CategoryIndex, [CreateControlItems(), CreateWindowItems()]);

        return items;
    }

    private static NavigationItem CreateControlItems()
    {
        return new NavigationItem
        {
            Header = "Project controls",
            Description = "Views and controls that only the RevitLookup window uses.",
            PageType = typeof(CategoryPage),
            Icon = Symbol.PersonSettings,
            Children =
            [
                new NavigationItem
                {
                    Header = "SectionLayout",
                    Description = "The islands of a section, the tools above them, and the bar below them.",
                    PageType = typeof(SectionLayoutPage)
                },
                new NavigationItem
                {
                    Header = "FactsView",
                    Description = "The names and the values that describe an object in the details.",
                    PageType = typeof(FactsPage)
                },
                new NavigationItem
                {
                    Header = "Values of a row",
                    Description = "The values of the members with a template of RevitLookup.",
                    PageType = typeof(ValuesPage)
                },
                new NavigationItem
                {
                    Header = "ValueEditorView",
                    Description = "The field that changes a value in its row, and the previous value beside it.",
                    PageType = typeof(ValueEditorPage)
                },
                new NavigationItem
                {
                    Header = "ReleaseNotesView",
                    Description = "The notes of a release in the Markdown format.",
                    PageType = typeof(ReleaseNotesPage)
                },
                new NavigationItem
                {
                    Header = "ThemePreview",
                    Description = "A small picture of the window in a theme.",
                    PageType = typeof(ThemePreviewPage)
                },
                new NavigationItem
                {
                    Header = "GeometryPreview",
                    Description = "A shape with the command that draws it in Revit and its options.",
                    PageType = typeof(GeometryPreviewPage)
                },
                new NavigationItem
                {
                    Header = "CompoundStructureView",
                    Description = "The cross section of a compound structure with its materials.",
                    PageType = typeof(CompoundStructurePage)
                },
                new NavigationItem
                {
                    Header = "TreeSearchBox",
                    Description = "The search of the tree with the elements.",
                    PageType = typeof(TreeSearchPage)
                },
                new NavigationItem
                {
                    Header = "ChartCardView",
                    Description = "A chart with the values of one member.",
                    PageType = typeof(ChartCardPage)
                },
                new NavigationItem
                {
                    Header = "ValueSummaryView",
                    Description = "The most frequent values of a member, and a column of the table with them.",
                    PageType = typeof(ValueSummaryPage)
                },
                new NavigationItem
                {
                    Header = "MemberCallView",
                    Description = "The fields for the parameters of a member and the command that evaluates it.",
                    PageType = typeof(MemberCallPage)
                }
            ]
        };
    }

    private static NavigationItem CreateWindowItems()
    {
        return new NavigationItem
        {
            Header = "Project windows",
            Description = "The window of RevitLookup and its dialogs.",
            PageType = typeof(CategoryPage),
            Icon = Symbol.Desktop,
            Children =
            [
                new NavigationItem
                {
                    Header = "RevitLookup window",
                    Description = "The window for each supported version of Revit with an emulated model.",
                    PageType = typeof(MainWindowPage)
                },
                new NavigationItem
                {
                    Header = "Deletion dialog",
                    Description = "The question before the deletion of elements.",
                    PageType = typeof(DeletionDialogPage)
                },
                new NavigationItem
                {
                    Header = "Third-party software",
                    Description = "The libraries in RevitLookup and their licenses.",
                    PageType = typeof(SoftwareListPage)
                }
            ]
        };
    }
}
