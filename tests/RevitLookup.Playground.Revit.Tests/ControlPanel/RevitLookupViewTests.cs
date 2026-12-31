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

using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RevitLookupViewTests : IAsyncDisposable
{
    private const int RibbonIconSize = 32;

    private const string OpenButtonIcon = "RevitLookup32.png";

    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private RevitLookupViewModel ViewModel => _emulator.GetService<RevitLookupViewModel>();

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    public async Task Show_Commands_HaveNamesAndToolTipsOfRibbon(CancellationToken cancellationToken)
    {
        // Arrange
        var buttons = await ReadRibbonButtonsAsync(cancellationToken);
        Window.ShowTab("RevitLookup");

        // Act
        var openButton = Window.FindButton("Open RevitLookup");
        var commands = Window.FindVisible<SettingsCard>().Where(static card => card.IsClickEnabled).Select(static card => ($"{card.Header}", $"{card.Description}")).ToArray();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(buttons[0].Name).IsEqualTo(openButton.Content as string);
            await Assert.That(commands.SkipLast(1).Concat(ViewModel.Picks.Select(static pick => (pick.Name, pick.Description))))
                .IsEquivalentTo(buttons.Skip(1).Select(static button => (button.Name, button.ToolTip.TrimEnd('.'))), CollectionOrdering.Matching)
                .Because("a tooltip ends with a period, and the description of a card doesn't");
            await Assert.That(commands[^1].Item1).IsEqualTo("Inspect Sample Object");
        }
    }

    [Test]
    public async Task Show_Commands_HaveIconsOfRibbon(CancellationToken cancellationToken)
    {
        // Arrange
        var iconNames = (await ReadRibbonButtonsAsync(cancellationToken)).Select(static button => button.IconName).OfType<string>().ToArray();
        var ribbonIcons = iconNames.ToDictionary(static iconName => iconName, static iconName => Draw(new Image { Source = ReadRibbonIcon($"{iconName}{RibbonIconSize}-Light.png") }));
        Window.ShowTab("RevitLookup");

        // Act
        var symbols = Window.FindVisible<SettingsCard>().Where(static card => card.IsClickEnabled).Select(static card => ((SymbolIcon)card.HeaderIcon!).Symbol).ToArray();
        Window.Close();

        // The ribbon has no command for the sample object
        var ribbonSymbols = symbols.SkipLast(1).Concat(ViewModel.Picks.Select(static pick => pick.Icon));
        var mostSimilarNames = ribbonSymbols.Select(symbol => Draw(new SymbolIcon { FontSize = RibbonIconSize, Symbol = symbol })).Select(picture => ribbonIcons.MinBy(ribbonIcon => GetDifference(ribbonIcon.Value, picture)).Key);

        // Assert
        await Assert.That(mostSimilarNames).IsEquivalentTo(iconNames, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_Header_HasIconOfOpenButton(CancellationToken cancellationToken)
    {
        // Arrange
        var iconFiles = (await ReadRibbonButtonsAsync(cancellationToken)).Select(static button => button.IconName).OfType<string>().Select(static iconName => $"{iconName}{RibbonIconSize}-Light.png").Append(OpenButtonIcon);
        var ribbonIcons = iconFiles.ToDictionary(static iconFile => iconFile, static iconFile => Draw(new Image { Source = ReadRibbonIcon(iconFile) }));
        Window.ShowTab("RevitLookup");

        // Act
        var image = (Image)Window.Header.Picture!;
        var icon = (Bitmap)image.Source!;
        Window.Close();

        // Assert
        var picture = Draw(new Image { Source = icon });
        await Assert.That(ribbonIcons.MinBy(ribbonIcon => GetDifference(ribbonIcon.Value, picture)).Key).IsEqualTo(OpenButtonIcon);
        await Assert.That(icon.PixelSize.Width).IsGreaterThanOrEqualTo((int)(2 * image.Width)).Because("a screen can have a scale of 200%");
    }

    [Test]
    public async Task ObjectToPick_OtherObject_ChangesCard()
    {
        // Arrange
        Window.ShowTab("RevitLookup");

        // Act
        Window.Choose("Object to pick", "Linked Element");
        var card = Window.FindVisible<SettingsCard>().Single(static card => card.Header is "Pick Linked Element");
        Window.Close();

        // Assert
        await Assert.That(card.Description).IsEqualTo("Select a linked element to see its properties and methods");
        await Assert.That(card.HeaderIcon).IsTypeOf<SymbolIcon>().And.Member(static icon => icon.Symbol, static symbol => symbol.IsEqualTo(Symbol.Link));
    }

    [Test]
    public async Task OpenRevitLookup_Click_ShowsProcessUntilCrash(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("RevitLookup");
        var stateBefore = Window.Header.State;
        var crashButton = Window.FindButton("Crash");
        var canCrashBefore = crashButton.IsEffectivelyEnabled;

        // Act
        Window.ClickButton("Open RevitLookup");
        await Window.WaitAsync(() => ViewModel.ProcessId is not null, cancellationToken);
        var textOfRunningProcess = Window.FindVisible<SelectableTextBlock>().Single().Text;
        var processId = Session.ProcessId;
        var state = Window.Header.State;
        var canCrash = crashButton.IsEffectivelyEnabled;
        Window.Click(crashButton);
        await Window.WaitAsync(() => ViewModel.ProcessId is null, cancellationToken);
        var textAfterCrash = Window.FindVisible<SelectableTextBlock>().Single().Text;
        var stateAfterCrash = Window.Header.State;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(canCrashBefore).IsFalse();
            await Assert.That(canCrash).IsTrue();
            await Assert.That((stateBefore, state, stateAfterCrash)).IsEqualTo(("Not running", "Running", "Not running"));
            await Assert.That(textOfRunningProcess).IsEqualTo($"{processId}");
            await Assert.That(textAfterCrash).IsEqualTo("Not running");
            await Assert.That(ViewModel.HasFailed).IsFalse();
        }
    }

    [Test]
    public async Task Show_ProcessEnds_ShowsNotRunning(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("RevitLookup");
        Window.ClickButton("Open RevitLookup");
        await Window.WaitAsync(() => Window.Header.State is "Running", cancellationToken);
        using var process = Process.GetProcessById(Session.ProcessId!.Value);

        // Act
        process.Kill();

        // Assert
        await Window.WaitAsync(() => Window.Header.State is "Not running", cancellationToken);
        await Assert.That(Window.FindVisible<SelectableTextBlock>().Single().Text).IsEqualTo("Not running");
        Window.Close();
    }

    [Test]
    [Arguments("Inspect Selection", "Autodesk.Revit.DB.Wall")]
    [Arguments("Inspect Active View", "Autodesk.Revit.DB.ViewPlan")]
    [Arguments("Inspect Document", "Autodesk.Revit.DB.Document")]
    public async Task InspectRow_Click_OpensObject(string rowName, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        var requests = ObserveRequests();
        Window.ShowTab("Documents");
        Window.Choose("Selection", "Wall");
        Window.OpenTab("RevitLookup");

        // Act
        Window.Click(Window.Find<SettingsCard>(rowName));
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var openedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(openedObjects.Objects.Single().Type).IsEqualTo(expectedType);
    }

    [Test]
    public async Task InspectSelection_EnterKeyWithoutSelection_OpensActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        var requests = ObserveRequests();
        Window.ShowTab("RevitLookup");

        // Act
        Window.Find<SettingsCard>("Inspect Selection").Focus();
        Window.Press(PhysicalKey.Enter);
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var openedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(openedObjects.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.ViewPlan");
    }

    [Test]
    [Arguments("Face", "Autodesk.Revit.DB.PlanarFace")]
    [Arguments("Linked Element", "Autodesk.Revit.DB.Wall")]
    public async Task Pick_Click_OpensObjectOfSelectedKind(string objectName, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        var requests = ObserveRequests();
        Window.ShowTab("RevitLookup");

        // Act
        Window.Choose("Object to pick", objectName);
        Window.ClickButton("Pick");
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var pickedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo(expectedType);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InspectSampleObject_Click_OpensFirstSample(bool isDocumentOpen, CancellationToken cancellationToken)
    {
        // Arrange
        if (!isDocumentOpen)
        {
            Session.Addin.Revit.CloseDocument(Session.Addin.Revit.Session.ActiveDocument!);
        }

        var requests = ObserveRequests();
        Window.ShowTab("RevitLookup");

        // Act
        Window.Click(Window.Find<SettingsCard>("Inspect Sample Object"));
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var sample = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(sample.Objects.Single().Path).IsEqualTo("Samples[\"Sample 1\"]");
    }

    [Test]
    public async Task Crash_ThirdTime_ShowsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("RevitLookup");

        // Act
        for (var crash = 0; crash < 3; crash++)
        {
            await ViewModel.OpenWindowCommand.ExecuteAsync(null);
            await ViewModel.CrashWindowCommand.ExecuteAsync(null);
        }

        await Window.WaitAsync(() => ViewModel.HasFailed, cancellationToken);
        var message = Window.FindVisible<InfoBar>().Single();
        Window.Close();

        // Assert
        await Assert.That(message.Title).IsEqualTo("RevitLookup failed");
        await Assert.That(message.Message).Contains("The window process ended unexpectedly.");
    }

    /// <summary>
    ///     Records the objects that the next window process opens.
    /// </summary>
    private List<(IInspection Inspection, IReadOnlyList<string> ObjectIds)> ObserveRequests()
    {
        var requests = new List<(IInspection, IReadOnlyList<string>)>();
        Session.Addin.WindowConnected += (_, contracts) => contracts.Session.WindowRequested += (_, request) => requests.Add((contracts.Inspection!, request.ObjectIds));

        return requests;
    }

    /// <summary>
    ///     Reads the texts, the icons, and the tooltips of the buttons from the source of the ribbon.
    /// </summary>
    /// <remarks>The button that opens the window has the icon of the product, which has no name in the result.</remarks>
    private static async Task<IReadOnlyList<(string Name, string? IconName, string ToolTip)>> ReadRibbonButtonsAsync(CancellationToken cancellationToken)
    {
        await using var source = typeof(RevitLookupViewTests).Assembly.GetManifestResourceStream("RevitRibbon.cs")!;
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
                { Method: GenericNameSyntax { Identifier.Text: "AddCommand" }, Arguments: [_, var name, var iconName, var toolTip] } => (name, iconName, toolTip),
                { Method: MemberAccessExpressionSyntax { Name.Identifier.Text: "SetToolTip" }, Arguments: [var toolTip] } => (openName, null, toolTip),
                _ => default((string Name, string? IconName, string ToolTip))
            })
            .Where(static button => button != default)
            .ToArray();

        static string GetText(ExpressionSyntax expression)
        {
            return expression is LiteralExpressionSyntax literal ? literal.Token.ValueText : $"{expression}";
        }
    }

    private static Bitmap ReadRibbonIcon(string iconFile)
    {
        using var stream = typeof(RevitLookupViewTests).Assembly.GetManifestResourceStream(iconFile)!;

        return new Bitmap(stream);
    }

    /// <summary>
    ///     Draws an icon in the size of the large ribbon button.
    /// </summary>
    /// <returns>The channels of the pixels.</returns>
    private static byte[] Draw(Control icon)
    {
        var window = new Window
        {
            Width = RibbonIconSize,
            Height = RibbonIconSize,
            Background = Brushes.White,
            Foreground = Brushes.Black,
            RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = icon
        };

        window.Show();
        using var frame = window.CaptureRenderedFrame()!;
        window.Close();

        using var buffer = frame.Lock();
        var pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, startIndex: 0, pixels.Length);

        return pixels;
    }

    private static int GetDifference(byte[] first, byte[] second)
    {
        return first.Zip(second, static (firstChannel, secondChannel) => Math.Abs(firstChannel - secondChannel)).Sum();
    }
}
