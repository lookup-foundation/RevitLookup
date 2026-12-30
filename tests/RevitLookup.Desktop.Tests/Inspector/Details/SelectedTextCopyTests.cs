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

using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Modules;
using RevitLookup.Desktop.Reference;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Reference;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SelectedTextCopyTests
{
    [Test]
    [Arguments("CrossSection", new[] { "Possible values", "Performance" })]
    [Arguments("Width", new[] { "Converter", "Performance" })]
    [Arguments("CurtainGrid", new[] { "Performance" })]
    public async Task Show_Member_HasOnlySelectableTexts(string name, string[] expectedLabels, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.ShowMemberAsync(name, cancellationToken);

        // Assert
        await Assert.That(FindLabels(window.Details)).IsEquivalentTo(expectedLabels);
    }

    [Test]
    public async Task Show_Object_HasOnlySelectableTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);

        // Act
        await window.WaitForSummaryAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(FindLabels(window.Details)).IsEquivalentTo(["Exceptions"]);
    }

    [Test]
    public async Task Show_Module_HasOnlySelectableTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(1200, 800);
        window.Open(Section.Modules);
        var modules = (ModulesViewModel)window.ViewModel.GetSection(Section.Modules);
        await window.WaitAsync(() => modules.Rows.Count > 0, cancellationToken);

        // Act
        modules.SearchText = "Newtonsoft";
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(FindLabels(window.FindVisible<KeyValueList>().Single().GetVisualParent<StackPanel>()!)).IsEquivalentTo(["In other load contexts"]);
    }

    [Test]
    public async Task Copy_FullNameOfModule_ContainsOnlyVisibleCharacters(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(1200, 800);
        window.Open(Section.Modules);
        var modules = (ModulesViewModel)window.ViewModel.GetSection(Section.Modules);
        await window.WaitAsync(() => modules.Rows.Count > 0, cancellationToken);
        var valueText = window.FindVisible<SelectableTextBlock>().Single(static text => text.DataContext is NamedValue { Name: "Full name" });

        // Act
        valueText.SelectAll();
        valueText.Copy();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo(modules.SelectedRow!.Module.FullName);
    }

    [Test]
    public async Task Show_Identifier_HasOnlySelectableTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Reference.SearchText = "ALL_MODEL_MARK";
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInParameter.ALL_MODEL_MARK");
        await window.WaitForElementsAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(FindLabels(window.FindVisible<IdentifierView>().Single())).IsEmpty();
    }

    // The key of a value and the text of a button describe the text or the action beside them
    private static IReadOnlyList<string> FindLabels(Control pane)
    {
        return
        [
            ..pane.FindVisible<TextBlock>()
                .Where(static text => text is not SelectableTextBlock && text.TemplatedParent is not (SymbolIcon or KeyValueItem))
                .Where(static text => text.FindAncestorOfType<Button>() is not { } button || button is { Content: not string, ContextFlyout: null })
                .Select(static text => text.VisibleText ?? string.Empty)
        ];
    }
}
