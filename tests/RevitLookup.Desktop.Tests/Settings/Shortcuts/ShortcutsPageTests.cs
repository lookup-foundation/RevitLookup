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
using Avalonia.Interactivity;
using RevitLookup.Contracts.Selection;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings.Shortcuts;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings.Shortcuts;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ShortcutsPageTests
{
    private static readonly (PhysicalKey Key, RawInputModifiers Modifiers)[] AllKeys =
    [
        .. from key in Enum.GetValues<PhysicalKey>()
        where key is >= PhysicalKey.A and <= PhysicalKey.Z or >= PhysicalKey.Digit0 and <= PhysicalKey.Digit9 or >= PhysicalKey.F1 and <= PhysicalKey.F12 or PhysicalKey.Enter or PhysicalKey.Backspace or PhysicalKey.Escape or PhysicalKey.Delete or PhysicalKey.Insert or PhysicalKey.Space
        from modifiers in new[] { RawInputModifiers.None, RawInputModifiers.Control, RawInputModifiers.Shift, RawInputModifiers.Alt, RawInputModifiers.Control | RawInputModifiers.Shift }
        select (key, modifiers)
    ];

    [Test]
    public async Task Groups_Page_EqualKeysOfWindow(CancellationToken cancellationToken)
    {
        // Act
        KeyGesture[] handledKeys =
        [
            .. await PressAsync(FocusTreeAsync, cancellationToken, AllKeys),
            .. await PressAsync(FocusTreeAsync, cancellationToken, (PhysicalKey.ArrowRight, RawInputModifiers.None)),
            .. await PressAsync(ExpandRowAsync, cancellationToken, (PhysicalKey.ArrowLeft, RawInputModifiers.None)),
            .. await PressAsync(FocusMemberAsync, cancellationToken, AllKeys),
            .. await PressAsync(StartPickAsync, cancellationToken, (PhysicalKey.Escape, RawInputModifiers.None))
        ];

        // Assert
        // The tests of the tree and of the members click with Ctrl. The table of Revit.ini edits a cell with F2, but the event remains unhandled.
        var pageKeys = new ShortcutsPageViewModel().Groups
            .Where(static group => group.Name != "Revit")
            .SelectMany(static group => group.Shortcuts)
            .Where(static shortcut => shortcut.Keys is not ("Ctrl+Click" or "F2"))
            .SelectMany(Parse)
            .ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(pageKeys.Except(handledKeys)).IsEmpty().Because("the window must respond to each key of the page");
            await Assert.That(handledKeys.Except(pageKeys).Where(static gesture => !IsKeyOfList(gesture))).IsEmpty().Because("the page must list each key of the window");
        }
    }

    [Test]
    public async Task Parts_TwoCombinations_SeparateKeysAndWord()
    {
        // Act
        var shortcut = new Shortcut("Open a section", "Ctrl+1 to Ctrl+7");

        // Assert
        await Assert.That(shortcut.Parts).IsEquivalentTo(
        [
            new ShortcutPart("Ctrl", IsKey: true),
            new ShortcutPart("1", IsKey: true),
            new ShortcutPart("to", IsKey: false),
            new ShortcutPart("Ctrl", IsKey: true),
            new ShortcutPart("7", IsKey: true)
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Page_PageDown_ScrollsToLastShortcut(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 900, height: 600);
        window.OpenPage("Shortcuts");
        var page = window.FindVisible<ShortcutsPage>().Single();

        // Act
        window.Press(PhysicalKey.Tab);
        window.Press(PhysicalKey.Tab);
        var isFocused = page.IsFocused;
        for (var press = 0; press < 5; press++)
        {
            window.Press(PhysicalKey.PageDown);
        }

        // Assert
        await Assert.That(isFocused).IsTrue();
        await Assert.That(window.GetPlace(page).Bottom).IsLessThan(600);
    }

    private static async Task<IReadOnlyCollection<KeyGesture>> PressAsync(Func<ConnectedDesktop, MainWindow, CancellationToken, Task> focusAsync, CancellationToken cancellationToken, params (PhysicalKey Key, RawInputModifiers Modifiers)[] keys)
    {
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var handledKeys = new HashSet<KeyGesture>();
        window.AddHandler(InputElement.KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        await focusAsync(desktop, window, cancellationToken);

        foreach (var (key, modifiers) in keys)
        {
            var handledCount = handledKeys.Count;
            window.KeyPressQwerty(key, modifiers);
            window.KeyReleaseQwerty(key, modifiers);
            if (handledKeys.Count == handledCount)
            {
                continue;
            }

            ConnectedDesktop.Settle();
            foreach (var newWindow in desktop.Windows.Skip(1).Where(static newWindow => newWindow.IsVisible))
            {
                newWindow.Close();
            }

            window.Activate();
            await focusAsync(desktop, window, cancellationToken);
        }

        return handledKeys;

        void OnWindowKeyDown(object? sender, KeyEventArgs eventArgs)
        {
            if (eventArgs.Handled)
            {
                handledKeys.Add(new KeyGesture(eventArgs.Key, eventArgs.KeyModifiers));
            }
        }
    }

    private static async Task FocusTreeAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        window.Open(Section.Model);
        await window.WaitForRowsAsync(cancellationToken);
        window.Click(window.FindRow("Materials"));
    }

    private static async Task ExpandRowAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Materials"), cancellationToken);
    }

    private static async Task FocusMemberAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        window.Open(Section.Model);

        // F6 selects the value in Revit, and a window that follows the selection opens it during the next key
        window.Explorer.IsFollowing = false;
        if (window.OpenedObject?.Type != "Autodesk.Revit.DB.Wall")
        {
            desktop.Addin.Session.RequestWindow([desktop.Addin.Revit.Session.Document!.Walls[0]]);
        }

        await window.WaitForMembersAsync(cancellationToken);
        window.Select("WallType");

        // F8 evaluates the member again, and the next key requires its value
        await window.WaitAsync(() => window.GetMember("WallType").CanRepeat, cancellationToken);
    }

    private static async Task StartPickAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        window.Explorer.PickCommand.Execute(PickKind.Edge);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);
    }

    // The list selects a row with the space bar and with Enter together with another modifier
    private static bool IsKeyOfList(KeyGesture gesture)
    {
        return gesture is { Key: Key.Space } or { Key: Key.Enter, KeyModifiers: not (KeyModifiers.None or KeyModifiers.Shift) };
    }

    private static IEnumerable<KeyGesture> Parse(Shortcut shortcut)
    {
        if (shortcut.Keys.Split(" to ") is [var first, var last])
        {
            var (firstGesture, lastGesture) = (ParseGesture(first), ParseGesture(last));

            return Enumerable.Range((int)firstGesture.Key, lastGesture.Key - firstGesture.Key + 1).Select(key => new KeyGesture((Key)key, firstGesture.KeyModifiers));
        }

        return shortcut.Keys.Split(" and ").Select(ParseGesture);
    }

    private static KeyGesture ParseGesture(string text)
    {
        var names = text.Split('+');
        var key = names[^1] switch
        {
            "Esc" => Key.Escape,
            "Backspace" => Key.Back,
            [var digit] when char.IsDigit(digit) => Key.D0 + (digit - '0'),
            var name => Enum.Parse<Key>(name)
        };

        return new KeyGesture(key, names[..^1].Aggregate(KeyModifiers.None, static (modifiers, name) => modifiers | (name is "Ctrl" ? KeyModifiers.Control : Enum.Parse<KeyModifiers>(name))));
    }
}
