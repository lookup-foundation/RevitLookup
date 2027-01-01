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

using System.Collections;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Calls;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Sessions;
using TUnit.Assertions.Enums;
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
        await window.WaitAsync(() => member is { IsPending: false, IsWaitingForArguments: false }, cancellationToken);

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
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "GetAttachmentIds", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await desktop.WaitForNextObjectAsync(window, timeProvider, cancellationToken);
        window.Details.FindVisible<ComboBox>().Single().SelectedItem = "Base";
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(FindButton(window));
        await desktop.ReportWaitAsync(cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => member is { IsPending: false, IsWaitingForArguments: false } && !window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
        await Assert.That(desktop.Requests!.Count(EvaluationMethod)).IsEqualTo(1);
    }

    [Test]
    public async Task PressEnter_WrongArgument_MarksField(CancellationToken cancellationToken)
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
        await window.WaitAsync(() => member.Call!.Arguments[0].HasErrors, cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);
        var texts = window.DetailsTexts;
        window.Press(PhysicalKey.A, RawInputModifiers.Control);
        window.KeyTextInput("1");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member is { IsPending: false, IsWaitingForArguments: false }, cancellationToken);
        window.Press(PhysicalKey.Escape);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).Contains("Enter a whole number from -2147483648 to 2147483647.");
            await Assert.That(desktop.Requests!.Count(EvaluationMethod)).IsEqualTo(2);
            await Assert.That(member.Text).IsNotNull();
            await Assert.That(window.FindListRow(member.Name).IsFocused).IsTrue();
        }
    }

    [Test]
    public async Task Evaluate_TwoWrongArguments_MarksFirstField(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "IsValidTargetAttachment", cancellationToken);
        var fields = member.Call!.Arguments;

        // Act
        fields[1].Text = "first";
        window.Click(FindButton(window));
        await window.WaitAsync(() => fields.Any(static field => field.HasErrors), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(fields.Select(static field => field.Error)).IsEquivalentTo([null, "Enter the ID of an element."], CollectionOrdering.Matching);
            await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
            await Assert.That(member.IsWaitingForArguments).IsTrue();
        }
    }

    [Test]
    public async Task Evaluate_CollectionOfElementIds_SendsText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Addin.EntryPoints.GetFirstSample().Value, cancellationToken);
        var member = await SelectAsync(window, "CountElements", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitForDetailsAsync(cancellationToken);
        var placeholder = window.Details.FindVisible<TextBox>().Single().PlaceholderText;

        // Act
        window.KeyTextInput("1001, 1002");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member is { IsPending: false, IsWaitingForArguments: false }, cancellationToken);

        // Assert
        await Assert.That(placeholder).IsEqualTo("1001, 1002");
        await Assert.That(member.Member.State).IsEqualTo(MemberState.Evaluated);
    }

    [Test]
    [Arguments(0)]
    [Arguments(20)]
    public async Task Evaluate_DocumentWithSameName_SendsIdentifier(int delayMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];
        var project = desktop.Addin.Revit.OpenDocument(ModelSize.Empty);
        var window = await OpenAsync(desktop, wall, cancellationToken);
        var session = desktop.GetService<RevitSession>();
        session.UpdateState(session.State with { Documents = [..session.State.Documents.Select(static document => document with { Name = "Project1" })] });
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(delayMilliseconds) };
        var member = await SelectAsync(window, "IsValidTargetAttachment", cancellationToken);
        var field = window.Details.FindVisible<ComboBox>().Single();
        var names = field.Items.Cast<string>().ToArray();
        var selectedName = field.SelectedItem;

        // Act
        field.SelectedItem = names[1];
        member.Call!.Arguments[1].Text = "1001";
        window.Click(FindButton(window));
        await window.WaitAsync(() => member is { IsPending: false, IsWaitingForArguments: false }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).IsEquivalentTo(["Project1", "Project1 (2)"], CollectionOrdering.Matching);
            await Assert.That(selectedName).IsEqualTo("Project1");
            await Assert.That(member.Call.Arguments[0].Argument).IsEqualTo(project.Id);
            await Assert.That(member.Member.State).IsEqualTo(MemberState.Evaluated);
        }
    }

    [Test]
    public async Task CloseDocument_SelectedInOpenPane_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        var member = await SelectAsync(window, "IsValidTargetAttachment", cancellationToken);
        var field = window.Details.FindVisible<ComboBox>().Single();
        var name = field.SelectedItem;

        // Act
        var project = desktop.Addin.Revit.OpenDocument(ModelSize.Empty);
        await window.WaitAsync(() => field.ItemCount == 2, cancellationToken);
        var nameAfterOpening = field.SelectedItem;
        field.SelectedIndex = 1;
        desktop.Addin.Revit.CloseDocument(project);
        await window.WaitAsync(() => field.ItemCount == 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(name).IsEqualTo(desktop.Addin.Revit.Session.ActiveDocument!.Name);
            await Assert.That(nameAfterOpening).IsEqualTo(name);
            await Assert.That(field.SelectedItem).IsNull();
            await Assert.That(member.Call!.Arguments[0].Error).IsEqualTo("Revit closed the document. Select another one.");
        }
    }

    [Test]
    [Arguments("999", 0)]
    [Arguments("999", 20)]
    [Arguments("wall", 0)]
    public async Task Evaluate_MissingElement_ShowsReasonBelowField(string text, int delayMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var sample = ((IEnumerable)desktop.Addin.EntryPoints.Find("Samples")!).Cast<object>().First();
        var window = await OpenAsync(desktop, sample, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(delayMilliseconds) };
        var member = await SelectAsync(window, "GetViewTitle", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitForDetailsAsync(cancellationToken);

        // Act
        window.KeyTextInput(text == "wall" ? $"{desktop.Walls[1].Id}" : text);
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member.Call!.Arguments[0].HasErrors, cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts).Contains($"The document doesn't contain an object of the class View with the ID {member.Call!.Arguments[0].Text}.");
            await Assert.That(window.Details.FindVisible<TextBox>().Single().IsFocused).IsTrue();
            await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
            await Assert.That((member.IsPending, member.IsWaitingForArguments)).IsEqualTo((false, true));
        }
    }

    [Test]
    public async Task Select_MethodWithUnsupportedParameter_DisablesFieldWithReason(CancellationToken cancellationToken)
    {
        // Arrange
        const string reason = "Only a C# script can pass an argument of the type IList<Curve>.";

        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var sample = ((IEnumerable)desktop.Addin.EntryPoints.Find("Samples")!).Cast<object>().First();
        var window = await OpenAsync(desktop, sample, cancellationToken);

        // Act
        var member = await SelectAsync(window, "CountCurves", cancellationToken);
        window.Press(PhysicalKey.Enter);
        ConnectedDesktop.RunJobs();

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
        var window = await OpenAsync(desktop, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0], cancellationToken);

        // Act
        var member = await SelectAsync(window, "Rotate", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindListRow(member.Name).FindVisible<Badge>().Single().Content).IsEqualTo("not supported");
            await Assert.That(window.DetailsTexts).Contains("Only a C# script can call an extension with parameters.");
            await Assert.That(window.Details.FindVisible<MemberEvaluationView>()).IsEmpty();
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
        ConnectedDesktop.RunJobs();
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
    [Arguments("System.String", null)]
    [Arguments("Autodesk.Revit.DB.ElementId", "Interior - 118mm Partition, ID875211")]
    public async Task Evaluate_ArgumentOfSeveralOverloads_CallsOpenedOne(string parameterType, string? expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Addin.Revit.Session.ActiveDocument!, cancellationToken);
        var member = window.Members.Single(member => member.Declaration.Name == "GetElement" && member.Declaration.Parameters![0].Type == parameterType);
        member.Find();
        await window.WaitForDetailsAsync(cancellationToken);

        // Act
        member.Call!.Arguments[0].Text = $"{desktop.Walls[0].Id}";
        member.Call.EvaluateCommand.Execute(null);
        await window.WaitAsync(() => member is { IsPending: false, IsWaitingForArguments: false }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow).IsEqualTo(member);
            await Assert.That((member.Member.Value as ObjectValue)?.Text).IsEqualTo(expectedText);
            await Assert.That(member.Member.Parameters![0].Type).IsEqualTo(parameterType);
        }
    }

    [Test]
    [Arguments("FindValue<T>(string)", 1)]
    [Arguments("CreateValue<T>()", 0)]
    public async Task Select_GenericMethod_StatesReason(string name, int expectedFieldCount, CancellationToken cancellationToken)
    {
        // Arrange
        const string reason = "Only a C# script can call a generic method.";

        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.OpenSampleAsync();
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.MemberList.HasMethodsWithParameters = true;
        ConnectedDesktop.RunJobs();

        // Act
        await SelectAsync(window, name, cancellationToken);

        // Assert
        var fields = window.Details.FindVisible<MemberEvaluationView>().SelectMany(static view => view.FindVisible<TextBox>()).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(window.FindListRow(name).FindVisible<Badge>().Single().Content).IsEqualTo("not supported");
            await Assert.That(window.DetailsTexts).Contains(reason);
            await Assert.That(fields.Select(static field => (field.IsEffectivelyEnabled, ToolTip.GetTip(field)))).IsEquivalentTo(Enumerable.Repeat<(bool, object?)>((false, reason), expectedFieldCount));
        }
    }

    private static async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, object item, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, item);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.MemberList.HasMethodsWithParameters = true;
        ConnectedDesktop.RunJobs();

        return window;
    }

    private static async Task<MemberRow> SelectAsync(LookupWindow window, string name, CancellationToken cancellationToken)
    {
        var member = window.Members.First(member => member.Name == name || member.Declaration.Name == name);
        await window.ShowMemberAsync(member.Name, cancellationToken);
        window.Select(member.Name);

        return member;
    }

    private static Button FindButton(LookupWindow window)
    {
        return window.Details.FindVisible<MemberEvaluationView>().Single().FindVisible<Button>().Single(static button => button.Content is "Evaluate");
    }
}
