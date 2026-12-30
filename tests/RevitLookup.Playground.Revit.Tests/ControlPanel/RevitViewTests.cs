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
using Avalonia.Input;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RevitViewTests : IAsyncDisposable
{
    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    [Arguments(2022, false, false, false)]
    [Arguments(2023, false, false, true)]
    [Arguments(2024, false, true, true)]
    [Arguments(2025, true, true, true)]
    public async Task Version_OtherVersion_ShowsItsFeatures(int version, bool hasScripts, bool hasThemes, bool hasGeometrySelection)
    {
        // Arrange
        Window.ShowTab("Revit");

        // Act
        Window.Choose("Version", $"{version}");
        var title = Window.Header.Title;
        var features = Window.Find<ItemsControl>("Features").Items.Cast<RevitFeature>().ToArray();
        var isThemeEnabled = Window.Find<ListBox>("Theme").IsEffectivelyEnabled;
        var selectedTheme = Window.GetVisibleOption("Theme");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit.Session.RevitVersion).IsEqualTo(version);
            await Assert.That(title).IsEqualTo($"Autodesk Revit {version}");
            await Assert.That(Window.Title).IsEqualTo(title);
            await Assert.That(features).IsEquivalentTo([new RevitFeature("C# scripts", hasScripts), new RevitFeature("Dark theme", hasThemes), new RevitFeature("Selection of faces and edges", hasGeometrySelection)]);
            await Assert.That(isThemeEnabled).IsEqualTo(hasThemes);
            await Assert.That(selectedTheme).IsEqualTo(hasThemes ? "Sync with OS" : null);
        }
    }

    [Test]
    public async Task Restart_Click_StartsSameRevitAgain()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Revit");
        Window.Click(Window.Find<ToggleSwitch>("Open dialog"));

        // Act
        Window.ClickButton("Restart");
        var isDialogOpen = Window.Find<ToggleSwitch>("Open dialog").IsChecked;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsNotSameReferenceAs(revit);
            await Assert.That(Session.Addin.Revit.Session.RevitVersion).IsEqualTo(revit.Session.RevitVersion);
            await Assert.That(Session.Addin.Revit.ModelSize).IsEqualTo(revit.ModelSize);
            await Assert.That(isDialogOpen).IsFalse();
        }
    }

    [Test]
    [Arguments("Open dialog", "Switched on: open dialog")]
    [Arguments("Active command", "Switched on: active command")]
    [Arguments("Reject changes", "Switched on: 1 error")]
    [Arguments("Fail to read elements", "Switched on: 1 error")]
    [Arguments("Fail to draw geometry", "Switched on: 1 error")]
    [Arguments("Cancel saving", "Switched on: 1 error")]
    [Arguments("Fail to export", "Switched on: 1 error")]
    public async Task Switch_Click_MarksTabHeaderAndCard(string switchName, string expectedState)
    {
        // Arrange
        Window.ShowTab("Revit");
        var marksBefore = GetMarks();

        // Act
        Window.Click(Window.Find<ToggleSwitch>(switchName));
        var marks = GetMarks();
        Window.Click(Window.Find<ToggleSwitch>(switchName));
        var marksAfter = GetMarks();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(marksBefore).IsEqualTo(("Emulator", "", ""));
            await Assert.That(marks).IsEqualTo((expectedState, "Revit", switchName));
            await Assert.That(marksAfter).IsEqualTo(marksBefore);
        }
    }

    [Test]
    public async Task Reset_Click_SwitchesOffDelaysAndErrors()
    {
        // Arrange
        Window.ShowTab("Revit");
        Window.Choose("Version", "2025");
        Window.ClickOption("Theme", "Dark");
        var revit = Session.Addin.Revit;
        Window.Choose("Response delay", "100 ms");
        Window.Choose("Shortest delay", "1 s");
        foreach (var toggleSwitch in Window.FindVisible<ToggleSwitch>().ToArray())
        {
            Window.Click(toggleSwitch);
        }

        // Act
        var marksBefore = GetMarks();
        Window.OpenTab("Documents");
        var marksOnOtherTab = Window.MarkedTabs;
        Window.OpenTab("Revit");
        Window.ClickButton("Reset");
        var marks = GetMarks();
        var hasResetButton = Window.FindVisible<Button>().Any(static button => button.Content is "Reset");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(marksBefore).IsEqualTo(("Switched on: open dialog, active command, 2 delays, 5 errors", "Revit", "Response delay, Member delay, Open dialog, Active command, Reject changes, Fail to read elements, Fail to draw geometry, Cancel saving, Fail to export"));
            await Assert.That(marksOnOtherTab.Single()).IsEqualTo("Revit");
            await Assert.That(marks).IsEqualTo(("Emulator", "", ""));
            await Assert.That(hasResetButton).IsFalse();
            await Assert.That(revit.Delay).IsEqualTo(TimeSpan.Zero);
            await Assert.That(revit.Session.MemberDelay).IsEqualTo(new MemberDelay());
            await Assert.That(revit is { IsDialogOpen: false, IsCommandActive: false, ShouldFailDrawing: false, Session: { ShouldRejectTransactions: false, ShouldFailReading: false, ShouldCancelSaves: false, ShouldFailExports: false } }).IsTrue();
            await Assert.That((Session.Addin.Revit, revit.Session.RevitVersion, revit.Theme)).IsEqualTo((revit, 2025, RevitTheme.Dark)).Because("the version and the theme aren't delays or errors");
        }
    }

    [Test]
    public async Task Version_SwitchedOnDelayAndErrors_RemainOn()
    {
        // Arrange
        Window.ShowTab("Revit");
        Window.Choose("Response delay", "10 ms");
        Window.Click(Window.Find<ToggleSwitch>("Cancel saving"));
        Window.Click(Window.Find<ToggleSwitch>("Fail to export"));

        // Act
        Window.Choose("Version", "2024");
        var marks = GetMarks();
        Window.Close();

        // Assert
        await Assert.That(marks).IsEqualTo(("Switched on: 1 delay, 2 errors", "Revit", "Response delay, Cancel saving, Fail to export"));
    }

    [Test]
    public async Task Pick_RequestOfWindow_HasNoMarkAndRemainsAfterReset(CancellationToken cancellationToken)
    {
        // Arrange
        var contracts = Session.Addin.CreateCommandContracts();
        Window.ShowTab("Revit");

        // Act
        var pick = contracts.Selection!.PickAsync(new PickObjectRequest { PickKind = PickKind.Face }, cancellationToken);
        await Window.WaitAsync(() => Window.Find<ToggleSwitch>("Active command").IsChecked is true, cancellationToken);
        var marks = GetMarks();
        Window.Click(Window.Find<ToggleSwitch>("Reject changes"));
        Window.ClickButton("Reset");
        var activePickKind = Session.Addin.Selection.ActivePickKind;
        Window.ClickButton("Cancel");
        await pick;
        Window.Close();

        // Assert
        await Assert.That(marks).IsEqualTo(("Emulator", "", ""));
        await Assert.That(activePickKind).IsEqualTo(PickKind.Face);
    }

    [Test]
    public async Task Theme_ClickAndArrowKeys_ChangeThemeOfRevit()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Revit");

        // Act
        Window.ClickOption("Theme", "Dark");
        var themeAfterClick = revit.Theme;
        Window.Press(PhysicalKey.ArrowLeft);
        var themeAfterArrowKey = revit.Theme;
        Window.ClickOption("Theme", "Light", RawInputModifiers.Control);
        var selectedOption = Window.GetVisibleOption("Theme");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(themeAfterClick).IsEqualTo(RevitTheme.Dark);
            await Assert.That(themeAfterArrowKey).IsEqualTo(RevitTheme.Light);
            await Assert.That(selectedOption).IsEqualTo("Light");
        }
    }

    [Test]
    public async Task Theme_VersionWithoutThemes_ReturnsWithNextVersion()
    {
        // Arrange
        Window.ShowTab("Revit");
        Window.ClickOption("Theme", "Dark");

        // Act
        Window.Choose("Version", "2023");
        var selectedOptionWithoutThemes = Window.GetVisibleOption("Theme");
        Window.Choose("Version", "2024");
        var selectedOption = Window.GetVisibleOption("Theme");
        Window.Close();

        // Assert
        await Assert.That(selectedOptionWithoutThemes).IsNull();
        await Assert.That(selectedOption).IsEqualTo("Dark");
    }

    [Test]
    public async Task Delays_Options_ApplyToRunningRevit()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Revit");

        // Act
        Window.Choose("Response delay", "1 s");
        Window.Choose("Longest delay", "100 ms");
        Window.Choose("Shortest delay", "10 ms");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);
            await Assert.That(revit.Delay).IsEqualTo(TimeSpan.FromSeconds(1));
            await Assert.That(revit.Session.MemberDelay).IsEqualTo(new MemberDelay { Minimum = TimeSpan.FromMilliseconds(10), Maximum = TimeSpan.FromMilliseconds(100) });
        }
    }

    [Test]
    [Arguments("Longest delay", "100 ms", "Shortest delay", "1 s", 1_000, 1_000)]
    [Arguments("Shortest delay", "100 ms", "Longest delay", "10 ms", 10, 10)]
    [Arguments("Shortest delay", "100 ms", "Longest delay", "1 s", 100, 1_000)]
    public async Task MemberDelay_OppositeLimit_ChangesOtherOption(string firstName, string firstOption, string lastName, string lastOption, int expectedMinimum, int expectedMaximum)
    {
        // Arrange
        Window.ShowTab("Revit");
        Window.Choose(firstName, firstOption);

        // Act
        Window.Choose(lastName, lastOption);
        var texts = (Window.GetOption("Shortest delay"), Window.GetOption("Longest delay"));
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEqualTo((GetText(expectedMinimum), GetText(expectedMaximum)));
            await Assert.That(Session.Addin.Revit.Session.MemberDelay).IsEqualTo(new MemberDelay { Minimum = TimeSpan.FromMilliseconds(expectedMinimum), Maximum = TimeSpan.FromMilliseconds(expectedMaximum) });
        }

        static string GetText(int milliseconds) => milliseconds is 1_000 ? "1 s" : $"{milliseconds} ms";
    }

    [Test]
    public async Task Switches_Click_ApplyToRunningRevit()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Revit");
        var switches = Window.FindVisible<ToggleSwitch>().ToArray();
        var states = new Dictionary<string, string>();

        // Act
        foreach (var toggleSwitch in switches)
        {
            Window.Click(toggleSwitch);
            states[ControlPanelExtensions.GetName(toggleSwitch)!] = GetActiveStates();
            toggleSwitch.Focus();
            Window.Press(PhysicalKey.Space);
        }

        var statesAfterSpaceKey = GetActiveStates();
        Window.Close();

        // Assert
        await Assert.That(states).IsEquivalentTo(new Dictionary<string, string>
        {
            ["Open dialog"] = nameof(revit.IsDialogOpen),
            ["Active command"] = nameof(revit.IsCommandActive),
            ["Reject changes"] = nameof(revit.Session.ShouldRejectTransactions),
            ["Fail to read elements"] = nameof(revit.Session.ShouldFailReading),
            ["Fail to draw geometry"] = nameof(revit.ShouldFailDrawing),
            ["Cancel saving"] = nameof(revit.Session.ShouldCancelSaves),
            ["Fail to export"] = nameof(revit.Session.ShouldFailExports)
        });
        await Assert.That(statesAfterSpaceKey).IsEmpty();
        await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);

        string GetActiveStates()
        {
            (string Name, bool IsActive)[] allStates =
            [
                (nameof(revit.IsDialogOpen), revit.IsDialogOpen),
                (nameof(revit.IsCommandActive), revit.IsCommandActive),
                (nameof(revit.Session.ShouldRejectTransactions), revit.Session.ShouldRejectTransactions),
                (nameof(revit.Session.ShouldFailReading), revit.Session.ShouldFailReading),
                (nameof(revit.ShouldFailDrawing), revit.ShouldFailDrawing),
                (nameof(revit.Session.ShouldCancelSaves), revit.Session.ShouldCancelSaves),
                (nameof(revit.Session.ShouldFailExports), revit.Session.ShouldFailExports)
            ];

            return string.Join(", ", allStates.Where(static state => state.IsActive).Select(static state => state.Name));
        }
    }

    private (string? State, string Tabs, string Cards) GetMarks()
    {
        return (Window.Header.State, string.Join(", ", Window.MarkedTabs), string.Join(", ", Window.MarkedCards));
    }
}
