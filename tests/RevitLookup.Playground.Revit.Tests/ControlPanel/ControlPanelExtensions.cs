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

using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Playground.Revit.ControlPanel;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

/// <summary>
///     Contains extension members for <see cref="ControlPanelWindow" /> to act as a person and to read the visible controls.
/// </summary>
internal static class ControlPanelExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="ControlPanelWindow" />.
    /// </summary>
    /// <param name="window">The window.</param>
    extension(ControlPanelWindow window)
    {
        /// <summary>
        ///     Gets the header of the visible tab.
        /// </summary>
        public PageHeader Header => window.FindVisible<PageHeader>().Single();

        /// <summary>
        ///     Gets the visible texts.
        /// </summary>
        public IReadOnlyList<string?> Texts => [.. window.FindVisible<TextBlock>().Select(static textBlock => textBlock.Text)];

        /// <summary>
        ///     Gets the names of the visible cards with the color of a switched-on delay or error.
        /// </summary>
        public IReadOnlyList<string?> MarkedCards
        {
            get
            {
                var markBrush = window.FindResource(window.ActualThemeVariant, "SystemFillColorCautionBackgroundBrush");

                return [.. window.FindVisible<SettingsCard>().Where(card => card.Background == markBrush).Select(GetName)];
            }
        }

        /// <summary>
        ///     Gets the names of the tabs with a dot.
        /// </summary>
        public IReadOnlyList<string?> MarkedTabs => [.. window.FindVisible<InfoBadge>().Select(static badge => GetName(badge.FindAncestorOfType<SegmentedItem>()!))];

        /// <summary>
        ///     Finds the visible controls of a type.
        /// </summary>
        /// <typeparam name="TControl">The type of the controls.</typeparam>
        /// <returns>The controls in the order of the visual tree.</returns>
        public IEnumerable<TControl> FindVisible<TControl>() where TControl : Control
        {
            return window.GetVisualDescendants().OfType<TControl>().Where(static control => control.IsEffectivelyVisible);
        }

        /// <summary>
        ///     Finds a visible control by the name that a screen reader says.
        /// </summary>
        /// <typeparam name="TControl">The type of the control.</typeparam>
        /// <param name="name">The name.</param>
        /// <returns>The control.</returns>
        public TControl Find<TControl>(string name) where TControl : Control
        {
            return window.FindVisible<TControl>().Single(control => GetName(control) == name);
        }

        /// <summary>
        ///     Finds a visible button by the name that a screen reader says.
        /// </summary>
        /// <param name="name">The name.</param>
        /// <returns>The button.</returns>
        /// <remarks>A card can have the name of its button.</remarks>
        public Button FindButton(string name)
        {
            return window.FindVisible<Button>().Single(button => button is not SettingsCard && GetName(button) == name);
        }

        /// <summary>
        ///     Shows the window with a tab.
        /// </summary>
        /// <param name="tabName">The name of the tab.</param>
        public void ShowTab(string tabName)
        {
            window.Show();
            window.OpenTab(tabName);
        }

        /// <summary>
        ///     Clicks a tab.
        /// </summary>
        /// <param name="tabName">The name of the tab.</param>
        public void OpenTab(string tabName)
        {
            Dispatcher.UIThread.RunJobs();
            window.Click(window.Find<SegmentedItem>(tabName));
        }

        /// <summary>
        ///     Scrolls to a control and clicks its center.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <param name="modifiers">The pressed keys.</param>
        public void Click(Control control, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            control.BringIntoView();
            Dispatcher.UIThread.RunJobs();

            var point = window.GetBounds(control).Center;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left, modifiers);
            window.MouseUp(point, MouseButton.Left, modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>
        ///     Clicks a button with a name.
        /// </summary>
        /// <param name="name">The name.</param>
        public void ClickButton(string name)
        {
            window.Click(window.FindButton(name));
        }

        /// <summary>
        ///     Clicks a control twice within the time of a double click.
        /// </summary>
        /// <param name="control">The control.</param>
        public void DoubleClick(Control control)
        {
            window.Click(control);
            window.Click(control);
        }

        /// <summary>
        ///     Presses and releases a key.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <param name="modifiers">The modifiers.</param>
        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPressQwerty(key, modifiers);
            window.KeyReleaseQwerty(key, modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>
        ///     Selects an option of a drop-down list with the arrow keys.
        /// </summary>
        /// <param name="name">The name of the list.</param>
        /// <param name="option">The text of the option.</param>
        public void Choose(string name, string option)
        {
            var comboBox = window.Find<ComboBox>(name);
            comboBox.Focus();

            foreach (var key in (PhysicalKey[])[PhysicalKey.ArrowDown, PhysicalKey.ArrowUp])
            {
                var previousIndex = -1;
                while (window.GetOption(name) != option && comboBox.SelectedIndex != previousIndex)
                {
                    previousIndex = comboBox.SelectedIndex;
                    window.Press(key);
                }
            }

            if (window.GetOption(name) != option)
            {
                throw new InvalidOperationException($"The list {name} has no option {option}.");
            }
        }

        /// <summary>
        ///     Clicks an option of a list with visible options.
        /// </summary>
        /// <param name="name">The name of the list.</param>
        /// <param name="option">The name of the option.</param>
        /// <param name="modifiers">The pressed keys.</param>
        public void ClickOption(string name, string option, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.Click(window.Find<SelectingItemsControl>(name).GetRealizedContainers().Single(container => GetName(container) == option), modifiers);
        }

        /// <summary>
        ///     Finds the selected option of a list with visible options.
        /// </summary>
        /// <param name="name">The name of the list.</param>
        /// <returns>The name of the option, or <see langword="null" /> if no option is selected.</returns>
        public string? GetVisibleOption(string name)
        {
            var list = window.Find<SelectingItemsControl>(name);

            return list.ContainerFromIndex(list.SelectedIndex) is { } container ? GetName(container) : null;
        }

        /// <summary>
        ///     Gets the text of the selected option.
        /// </summary>
        /// <param name="name">The name of the list.</param>
        /// <returns>The text.</returns>
        public string? GetOption(string name)
        {
            return window.Find<ComboBox>(name).GetVisualDescendants().OfType<TextBlock>().First(static textBlock => textBlock.IsEffectivelyVisible).Text;
        }

        /// <summary>
        ///     Finds the bounds of a control in the window.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <returns>The bounds in the coordinates of the window.</returns>
        public Rect GetBounds(Control control)
        {
            return new Rect(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);
        }

        /// <summary>
        ///     Processes the work of the user interface until a condition is true.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous wait.</returns>
        public async Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
        {
            Dispatcher.UIThread.RunJobs();

            while (!condition())
            {
                await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
                Dispatcher.UIThread.RunJobs();
            }
        }
    }

    /// <summary>
    ///     Finds the name that a screen reader says for a control.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <returns>The name.</returns>
    public static string? GetName(Control control)
    {
        return ControlAutomationPeer.CreatePeerForElement(control).GetName();
    }
}
