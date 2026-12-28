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
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.ControlPanel;
using RevitLookup.Playground.Desktop;
using RevitLookup.Playground.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPanelWindowTests : IAsyncDisposable
{
    private readonly TestPlayground _playground = new();

    private DesktopSession Session => _playground.Session;

    private ControlPanelViewModel ViewModel => _playground.GetService<ControlPanelViewModel>();

    public ValueTask DisposeAsync()
    {
        return _playground.DisposeAsync();
    }

    [Test]
    [Arguments(0, "Process ID")]
    [Arguments(1, "Random events")]
    [Arguments(2, "Response delay")]
    public async Task Show_EachTab_ContainsItsCards(int tabIndex, string expectedHeader)
    {
        // Arrange
        var window = _playground.GetService<ControlPanelWindow>();
        window.Show();

        // Act
        window.GetVisualDescendants().OfType<Segmented>().Single().SelectedIndex = tabIndex;
        Dispatcher.UIThread.RunJobs();
        var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(static textBlock => textBlock.Text).ToArray();
        window.Close();

        // Assert
        await Assert.That(texts).Contains(expectedHeader);
        await Assert.That(window.Title).IsEqualTo("Revit 2027");
    }

    [Test]
    public async Task Show_CommandsTab_HasNamesAndToolTipsOfRibbon(CancellationToken cancellationToken)
    {
        // Arrange
        var window = _playground.GetService<ControlPanelWindow>();
        var toolTips = await ReadRibbonToolTipsAsync(cancellationToken);

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var commands = window.GetVisualDescendants().OfType<SettingsCard>().Where(static card => card.IsClickEnabled).Select(static card => ($"{card.Header}", $"{card.Description}")).ToArray();
        window.Close();

        // Assert
        await Assert.That(commands.Concat(ViewModel.Commands.Picks.Select(static pick => (pick.Name, pick.Description)))).IsEquivalentTo(toolTips, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_ThemeOfRevitChanges_ChangesThemeOfPanel()
    {
        // Arrange
        var window = _playground.GetService<ControlPanelWindow>();
        window.Show();

        // Act
        ViewModel.Revit.Theme = RevitTheme.Dark;
        var darkTheme = window.ActualThemeVariant;
        ViewModel.Revit.Theme = RevitTheme.Light;
        var lightTheme = window.ActualThemeVariant;
        window.Close();

        // Assert
        await Assert.That(darkTheme).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(lightTheme).IsEqualTo(ThemeVariant.Light);
    }

    [Test]
    [Arguments(ModelSize.Empty, "0 model elements")]
    [Arguments(ModelSize.Medium, "5,000 model elements")]
    [Arguments(ModelSize.Large, "300,000 model elements")]
    public async Task ModelText_ModelSize_ContainsNumberOfGenerator(ModelSize modelSize, string expectedText)
    {
        // Act
        ViewModel.Revit.ModelSize = modelSize;

        // Assert
        await Assert.That(ViewModel.Revit.ModelText).IsEqualTo(expectedText);
    }

    [Test]
    public async Task RevitSettings_Changes_ApplyToRunningRevit()
    {
        // Arrange
        var settings = ViewModel.Revit;
        var revit = Session.Addin.Revit;

        // Act
        settings.Delay = TimeSpan.FromSeconds(1);
        settings.Theme = RevitTheme.Dark;
        settings.IsDialogOpen = true;
        settings.IsCommandActive = true;
        settings.GeometryDuration = TimeSpan.FromMilliseconds(100);
        settings.ShouldRejectTransactions = true;
        settings.ShouldFailDrawing = true;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);
            await Assert.That(revit.Delay).IsEqualTo(TimeSpan.FromSeconds(1));
            await Assert.That(revit.Theme).IsEqualTo(RevitTheme.Dark);
            await Assert.That(revit.IsDialogOpen).IsTrue();
            await Assert.That(revit.IsCommandActive).IsTrue();
            await Assert.That(revit.MemberDurations["Geometry"]).IsEqualTo(TimeSpan.FromMilliseconds(100));
            await Assert.That(revit.ShouldRejectTransactions).IsTrue();
            await Assert.That(revit.ShouldFailDrawing).IsTrue();
        }
    }

    [Test]
    [Arguments(2023, ModelSize.Medium, false)]
    [Arguments(2024, ModelSize.Empty, true)]
    public async Task RevitSettings_VersionAndModel_StartRevitAgain(int version, ModelSize modelSize, bool hasThemes)
    {
        // Arrange
        var settings = ViewModel.Revit;
        settings.IsDialogOpen = true;

        // Act
        settings.Version = version;
        settings.ModelSize = modelSize;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit.Session.RevitVersion).IsEqualTo(version);
            await Assert.That(Session.Addin.Revit.ModelSize).IsEqualTo(modelSize);
            await Assert.That(settings.HasThemes).IsEqualTo(hasThemes);
            await Assert.That(settings.IsDialogOpen).IsFalse();
        }
    }

    [Test]
    public async Task Document_SelectionAndDeletion_FollowRevit()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.SelectNextElementCommand.Execute(null);
        document.SelectNextElementCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var selectionText = document.SelectionText;
        document.DeleteSelectionCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selectionText).IsEqualTo("Doors: Single Flush 900 x 2100, ID 350211");
            await Assert.That(document.SelectedElements).IsEmpty();
            await Assert.That(document.DeleteSelectionCommand.CanExecute(null)).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(350211)).IsNull();
        }
    }

    [Test]
    public async Task Document_SelectDoors_SelectsDoorsOfOneLevel()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.SelectDoorsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.SelectedElements.Count).IsGreaterThan(1);
            await Assert.That(document.SelectedElements.Select(static element => (element.Category.Name, element.Level)).Distinct()).HasSingleItem();
            await Assert.That(document.SelectionText).IsEqualTo($"Doors: {document.SelectedElements.Count} elements");
        }
    }

    [Test]
    public async Task Document_ProjectWithoutDoors_DisablesCommandsOfDoors()
    {
        // Arrange
        var document = ViewModel.Document;
        var hadDoors = document.SelectDoorsCommand.CanExecute(null) && document.RenumberDoorsCommand.CanExecute(null);

        // Act
        ViewModel.Revit.ModelSize = ModelSize.Empty;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hadDoors).IsTrue();
            await Assert.That(document.SelectDoorsCommand.CanExecute(null)).IsFalse();
            await Assert.That(document.RenumberDoorsCommand.CanExecute(null)).IsFalse();
            await Assert.That(document.SelectNextElementCommand.CanExecute(null)).IsTrue();
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(10_000)]
    public async Task Document_RaiseEvents_RaisesSelectedNumber(int eventCount, CancellationToken cancellationToken)
    {
        // Arrange
        var document = ViewModel.Document;
        var events = Session.Addin.Events;
        await events.SubscribeAsync(new SubscribeRequest { Names = [.. events.ArgumentTypes.Keys] }, cancellationToken);
        var raisedCount = 0;
        events.Raised += (_, _) => raisedCount++;

        // Act
        document.EventCount = eventCount;
        document.RaiseEventsCommand.Execute(null);

        // Assert
        await Assert.That(raisedCount).IsEqualTo(eventCount);
        await Assert.That(document.EventCounts).Contains(eventCount);
    }

    [Test]
    public async Task Document_RejectedTransaction_ShowsMessageAndChangesNothing()
    {
        // Arrange
        var document = ViewModel.Document;
        ViewModel.Revit.ShouldRejectTransactions = true;

        // Act
        document.RenumberDoorsCommand.Execute(null);
        var rejectionMessage = document.RejectionMessage;
        document.CloseRejectionCommand.Execute(null);
        var hasRejectionAfterClosing = document.HasRejection;
        var descriptionAfterRejection = Session.Addin.Revit.Session.Document!.FindElement(350211)!.Description;
        ViewModel.Revit.ShouldRejectTransactions = false;
        document.RenumberDoorsCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rejectionMessage).IsEqualTo("Can't keep elements joined.");
            await Assert.That(descriptionAfterRejection).IsEqualTo("1");
            await Assert.That(hasRejectionAfterClosing).IsFalse();
            await Assert.That(document.HasRejection).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(350211)!.Description).IsEqualTo("101");
        }
    }

    [Test]
    public async Task Document_Closed_DisablesActions()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.IsDocumentOpen = false;
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(Session.Addin.Revit.IsDocumentOpen).IsFalse();
        await Assert.That(document.SelectNextElementCommand.CanExecute(null)).IsFalse();
        await Assert.That(document.RenumberDoorsCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task Document_WindowPicksFace_ShowsPickUntilDeveloperAnswers(CancellationToken cancellationToken)
    {
        // Arrange
        var document = ViewModel.Document;
        var pick = Session.Addin.Contracts.Selection!.PickAsync(new PickObjectRequest { PickKind = PickKind.Face }, cancellationToken);

        // Act
        Dispatcher.UIThread.RunJobs();
        var pickText = document.PickText;
        var selectedTabIndex = ViewModel.SelectedTabIndex;
        document.PickCommand.Execute(null);
        var result = await pick;
        Dispatcher.UIThread.RunJobs();
        var pickedObjects = await Session.Addin.Contracts.Inspection!.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [result.ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pickText).IsEqualTo("The window is waiting for a face.");
            await Assert.That(selectedTabIndex).IsEqualTo(1);
            await Assert.That(document.IsPickActive).IsFalse();
            await Assert.That(document.PickCommand.CanExecute(null)).IsFalse();
            await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.PlanarFace");
        }
    }

    [Test]
    public async Task Commands_SelectionAndCrash_StartWindowProcess()
    {
        // Arrange
        var commands = ViewModel.Commands;
        var requests = new List<WindowRequest>();
        Session.Addin.Session.WindowRequested += (_, request) => requests.Add(request);

        // Act
        await commands.OpenSelectionCommand.ExecuteAsync(null);
        var activeView = Session.Addin.Contracts.Inspection!.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests[0].ObjectIds }, CancellationToken.None);
        ViewModel.Document.SelectNextElementCommand.Execute(null);
        await commands.OpenSelectionCommand.ExecuteAsync(null);
        var wall = Session.Addin.Contracts.Inspection!.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests[1].ObjectIds }, CancellationToken.None);
        var canCrash = commands.CrashWindowCommand.CanExecute(null);
        await commands.CrashWindowCommand.ExecuteAsync(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((await activeView).Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.ViewPlan");
            await Assert.That((await wall).Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(canCrash).IsTrue();
            await Assert.That(commands.ProcessId).IsNull();
            await Assert.That(commands.HasFailed).IsFalse();
        }
    }

    [Test]
    [Arguments(PickKind.Face, "Autodesk.Revit.DB.PlanarFace")]
    [Arguments(PickKind.LinkedElement, "Autodesk.Revit.DB.RevitLinkInstance")]
    public async Task Commands_Pick_OpensObjectOfSelectedKind(PickKind kind, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        var commands = ViewModel.Commands;
        var requests = new List<WindowRequest>();
        Session.Addin.Session.WindowRequested += (_, request) => requests.Add(request);

        // Act
        commands.SelectedPick = commands.Picks.Single(pick => pick.Kind == kind);
        await commands.PickCommand.ExecuteAsync(null);
        var pickedObjects = await Session.Addin.Contracts.Inspection!.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo(expectedType);
        await Assert.That(commands.ProcessId).IsEqualTo(Session.ProcessId);
    }

    [Test]
    public async Task Commands_ThirdCrash_ShowsFailure(CancellationToken cancellationToken)
    {
        // Arrange
        var commands = ViewModel.Commands;
        var failure = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Session.Failed += (_, _) => failure.TrySetResult();

        // Act
        for (var crash = 0; crash < 3; crash++)
        {
            await commands.OpenWindowCommand.ExecuteAsync(null);
            await commands.CrashWindowCommand.ExecuteAsync(null);
        }

        await failure.Task.WaitAsync(cancellationToken);
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(commands.FailureMessage).Contains("The window process ended unexpectedly.");
    }

    /// <summary>
    ///     Reads the texts of the buttons with their tooltips from the source of the ribbon.
    /// </summary>
    private static async Task<IReadOnlyList<(string Name, string ToolTip)>> ReadRibbonToolTipsAsync(CancellationToken cancellationToken)
    {
        await using var source = typeof(ControlPanelWindowTests).Assembly.GetManifestResourceStream("RevitRibbon.cs")!;
        var root = await CSharpSyntaxTree.ParseText(SourceText.From(source), cancellationToken: cancellationToken).GetRootAsync(cancellationToken);
        var constants = root.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(static variable => variable.Initializer is { Value: LiteralExpressionSyntax }).ToDictionary(static variable => variable.Identifier.Text, static variable => GetText(variable.Initializer!.Value));
        var create = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Single(static method => method.Identifier.Text == "Create");

        var calls = create.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Select(call => (Method: call.Expression, Arguments: call.ArgumentList.Arguments.Select(argument => constants.GetValueOrDefault($"{argument.Expression}") ?? GetText(argument.Expression)).ToArray()))
            .ToArray();

        var openName = calls.Single(static call => call.Method is MemberAccessExpressionSyntax { Name: GenericNameSyntax { Identifier.Text: "AddPushButton" } }).Arguments.Single();

        return calls
            .Select(call => call switch
            {
                { Method: GenericNameSyntax { Identifier.Text: "AddCommand" }, Arguments: [_, var name, _, var toolTip] } => (name, toolTip),
                { Method: MemberAccessExpressionSyntax { Name.Identifier.Text: "SetToolTip" }, Arguments: [var toolTip] } => (openName, toolTip),
                _ => default
            })
            .Where(static command => command != default)
            .ToArray();

        static string GetText(ExpressionSyntax expression)
        {
            return expression is LiteralExpressionSyntax literal ? literal.Token.ValueText : $"{expression}";
        }
    }
}
