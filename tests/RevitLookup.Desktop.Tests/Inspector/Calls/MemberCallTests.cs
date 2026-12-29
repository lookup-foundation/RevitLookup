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
using Avalonia.Headless;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Calls;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Calls;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MemberCallTests
{
    private const string EvaluationMethod = "inspection/evaluate";

    [Test]
    public async Task PressEnter_MethodWithEnumeration_OffersNamesInPane(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "GetAttachmentIds", cancellationToken);

        // Act
        window.Press(PhysicalKey.Enter);
        await window.WaitForDetailsAsync(cancellationToken);
        var field = window.Details.FindVisible<ComboBox>().Single();
        var names = field.Items.Cast<string>().ToArray();
        var hasFocus = field.IsFocused;
        field.SelectedItem = "Base";
        window.Click(FindButton(window));
        await window.WaitAsync(() => member is { IsPending: false, RequiresArguments: false }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).IsEquivalentTo(["Top", "Base"]);
            await Assert.That(hasFocus).IsTrue();
            await Assert.That(member.Member.Value).IsNotNull();
            await Assert.That(member.Call!.Arguments[0].Text).IsEqualTo("Base");
        }
    }

    [Test]
    public async Task Evaluate_OpenDialogInRevit_ShowsOneMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "GetAttachmentIds", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitForDetailsAsync(cancellationToken);
        window.Details.FindVisible<ComboBox>().Single().SelectedItem = "Base";
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(FindButton(window));
        await window.WaitAsync(() => window.FindVisible<InfoBar>().Any(), cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => member is { IsPending: false, RequiresArguments: false } && !window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
        await Assert.That(desktop.Requests!.Count(EvaluationMethod)).IsEqualTo(1);
    }

    [Test]
    public async Task PressEnter_WrongArgument_MarksFieldBeforeRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "IsWrappingAtLocationAllowed", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitForDetailsAsync(cancellationToken);

        // Act
        window.KeyTextInput("first");
        window.Press(PhysicalKey.Enter);
        ConnectedDesktop.Settle();
        var texts = window.DetailsTexts;
        var requestCount = desktop.Requests!.Count(EvaluationMethod);
        window.Press(PhysicalKey.A, RawInputModifiers.Control);
        window.KeyTextInput("1");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member is { IsPending: false, RequiresArguments: false }, cancellationToken);
        window.Press(PhysicalKey.Escape);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).Contains("Enter a whole number from -2147483648 to 2147483647.");
            await Assert.That(requestCount).IsEqualTo(0);
            await Assert.That(desktop.Requests!.Count(EvaluationMethod)).IsEqualTo(1);
            await Assert.That(member.Text).IsNotNull();
            await Assert.That(window.FindListRow(member.Name).IsFocused).IsTrue();
        }
    }

    [Test]
    public async Task Evaluate_CollectionOfElementIds_SendsText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "EvaluateParameterValues", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitForDetailsAsync(cancellationToken);
        var placeholder = window.Details.FindVisible<TextBox>().Single().PlaceholderText;

        // Act
        window.KeyTextInput("1001, 1002");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member is { IsPending: false, RequiresArguments: false }, cancellationToken);

        // Assert
        await Assert.That(placeholder).IsEqualTo("1001, 1002");
        await Assert.That(member.Member.State).IsEqualTo(MemberState.Evaluated);
    }

    [Test]
    public async Task Select_MethodWithUnsupportedParameter_DisablesFieldWithReason(CancellationToken cancellationToken)
    {
        // Arrange
        const string reason = "Only a C# script can pass an argument of the type IList<Subelement>.";

        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);

        // Act
        var member = await SelectAsync(window, "DeleteSubelements", cancellationToken);
        window.Press(PhysicalKey.Enter);
        ConnectedDesktop.Settle();

        // Assert
        var field = window.Details.FindVisible<TextBox>().Single();
        var button = FindButton(window);
        var badge = window.FindListRow(member.Name).FindVisible<Badge>().Single();

        using (Assert.Multiple())
        {
            await Assert.That((field.IsEffectivelyEnabled, field.PlaceholderText)).IsEqualTo((false, "Not supported"));
            await Assert.That(field.FindVisible<SymbolIcon>().Single().Symbol).IsEqualTo(Symbol.Warning);
            await Assert.That(ToolTip.GetTip(field)).IsEqualTo(reason);
            await Assert.That(button.IsEffectivelyEnabled).IsFalse();
            await Assert.That(ToolTip.GetTip(button)).IsEqualTo(reason);
            await Assert.That(window.Details.FindVisible<CheckBox>().Single().IsEffectivelyEnabled).IsFalse();
            await Assert.That(badge.Content).IsEqualTo("not supported");
            await Assert.That(member.CanEvaluate).IsFalse();
            await Assert.That(desktop.Requests!.Count(EvaluationMethod)).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Select_ExtensionWithParameters_ShowsReasonWithoutButton(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Addin.Revit.Session.Document!.GetElements("Doors")[0], cancellationToken);

        // Act
        var member = await SelectAsync(window, "AllowFramingJoinAtEnd", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindListRow(member.Name).FindVisible<Badge>().Single().Content).IsEqualTo("not supported");
            await Assert.That(window.DetailsTexts).Contains("Only a C# script can call an extension with parameters.");
            await Assert.That(window.Details.FindVisible<MemberCallView>()).IsEmpty();
            await Assert.That(member.CanEvaluate).IsFalse();
        }
    }

    [Test]
    public async Task Evaluate_ChangeOutsideTransaction_RequiresCheckBox(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "Flip()", cancellationToken);

        // Act
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => !member.IsPending, cancellationToken);
        ConnectedDesktop.Settle();
        var texts = window.FindListRow(member.Name).FindVisible<TextBlock>().Select(static text => text.VisibleText).ToArray();
        await window.WaitForDetailsAsync(cancellationToken);
        window.Click(window.Details.FindVisible<CheckBox>().Single());
        window.Click(FindButton(window));
        await window.WaitAsync(() => member is { IsPending: false, CanEvaluate: false }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).Contains("Transaction required");
            await Assert.That(member.IsTransactionRequired).IsFalse();
            await Assert.That(member.Member.Value).IsTypeOf<VoidValue>();
        }
    }

    [Test]
    public async Task Evaluate_ArgumentOfOtherOverload_SelectsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Addin.Revit.Session.Document!, cancellationToken);
        var overloads = window.Members.Where(static member => member.Declaration.Name == "GetElement").ToDictionary(static member => member.Declaration.Parameters![0].Type);
        var member = overloads["System.String"];
        member.Find();
        await window.WaitForDetailsAsync(cancellationToken);

        // Act
        member.Call!.Arguments[0].Text = $"{desktop.Walls[0].Id}";
        member.Call.EvaluateCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.SelectedRow != member, cancellationToken);

        // Assert
        var overload = overloads["Autodesk.Revit.DB.ElementId"];

        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow).IsEqualTo(overload);
            await Assert.That(overload.CanOpen).IsTrue();
            await Assert.That(overload.Call!.Arguments[0].Text).IsEqualTo(member.Call.Arguments[0].Text);
            await Assert.That(member.RequiresArguments).IsTrue();
        }
    }

    private static async Task<MainWindow> OpenAsync(ConnectedDesktop desktop, SampleObject item, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, item);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.Options.HasMethodsWithParameters = true;
        ConnectedDesktop.Settle();

        return window;
    }

    private static async Task<MemberRow> SelectAsync(MainWindow window, string name, CancellationToken cancellationToken)
    {
        var member = window.Members.First(member => member.Name == name || member.Declaration.Name == name);
        await window.ShowMemberAsync(member.Name, cancellationToken);
        window.Select(member.Name);

        return member;
    }

    private static Button FindButton(MainWindow window)
    {
        return window.Details.FindVisible<MemberCallView>().Single().FindVisible<Button>().Single(static button => button.Content is "Evaluate");
    }
}
