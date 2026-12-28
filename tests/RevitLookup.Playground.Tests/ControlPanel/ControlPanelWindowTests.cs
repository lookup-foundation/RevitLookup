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
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.ControlPanel;
using RevitLookup.Playground.Desktop;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPanelWindowTests : IAsyncDisposable
{
    private readonly ServiceProvider _services = PlaygroundHost.CreateBuilder([]).Services.BuildServiceProvider();

    private DesktopSession Session => _services.GetRequiredService<DesktopSession>();

    private ControlPanelViewModel ViewModel => _services.GetRequiredService<ControlPanelViewModel>();

    public ValueTask DisposeAsync()
    {
        return _services.DisposeAsync();
    }

    [Test]
    [Arguments(0, "Crash of the window")]
    [Arguments(1, "Transactions")]
    [Arguments(2, "Delay")]
    public async Task Show_EachTab_ContainsItsCards(int tabIndex, string expectedHeader)
    {
        // Arrange
        var window = _services.GetRequiredService<ControlPanelWindow>();
        window.Show();

        // Act
        window.GetVisualDescendants().OfType<TabControl>().Single().SelectedIndex = tabIndex;
        Dispatcher.UIThread.RunJobs();
        var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(static textBlock => textBlock.Text).ToArray();
        window.Close();

        // Assert
        await Assert.That(texts).Contains(expectedHeader);
        await Assert.That(window.Title).IsEqualTo("Revit 2027");
    }

    [Test]
    public async Task RevitSettings_Changes_ApplyToRunningRevit()
    {
        // Arrange
        var settings = ViewModel.Revit;
        var revit = Session.Addin.Revit;

        // Act
        settings.Delay = ResponseDelay.Long;
        settings.Theme = RevitTheme.Dark;
        settings.IsDialogOpen = true;
        settings.IsCommandActive = true;
        settings.IsGeometrySlow = true;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);
            await Assert.That(revit.Delay).IsEqualTo(ResponseDelay.Long);
            await Assert.That(revit.Theme).IsEqualTo(RevitTheme.Dark);
            await Assert.That(revit.IsDialogOpen).IsTrue();
            await Assert.That(revit.IsCommandActive).IsTrue();
            await Assert.That(revit.MemberDurations["Geometry"]).IsEqualTo(TimeSpan.FromSeconds(10));
        }
    }

    [Test]
    [Arguments(2023, ModelSize.Small, false)]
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
            await Assert.That(document.SelectedElement).IsNull();
            await Assert.That(document.DeleteSelectionCommand.CanExecute(null)).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(350211)).IsNull();
        }
    }

    [Test]
    public async Task Document_FailedDrawing_AppliesToRunningRevit()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.ShouldFailDrawing = true;
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(Session.Addin.Revit.ShouldFailDrawing).IsTrue();
    }

    [Test]
    public async Task Document_RejectedTransaction_ShowsMessageAndChangesNothing()
    {
        // Arrange
        var document = ViewModel.Document;
        document.ShouldRejectTransactions = true;

        // Act
        document.RenumberDoorsCommand.Execute(null);
        var rejectionMessage = document.RejectionMessage;
        var descriptionAfterRejection = Session.Addin.Revit.Session.Document!.FindElement(350211)!.Description;
        document.ShouldRejectTransactions = false;
        document.RenumberDoorsCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rejectionMessage).IsEqualTo("Can't keep elements joined.");
            await Assert.That(descriptionAfterRejection).IsEqualTo("1");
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
        document.PickCommand.Execute(null);
        var result = await pick;
        Dispatcher.UIThread.RunJobs();
        var pickedObjects = await Session.Addin.Contracts.Inspection!.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [result.ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pickText).IsEqualTo("The window waits for a face.");
            await Assert.That(document.IsPickActive).IsFalse();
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
}
