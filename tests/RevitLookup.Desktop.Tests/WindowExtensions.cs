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
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Workspace;

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Contains extension members for <see cref="MainWindow" /> to act as a person and to read the visible controls.
/// </summary>
internal static class WindowExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Control" />.
    /// </summary>
    /// <param name="control">The window or a part of it.</param>
    extension(Control control)
    {
        /// <summary>
        ///     Finds the visible controls of a type.
        /// </summary>
        /// <typeparam name="TControl">The type of the controls.</typeparam>
        /// <returns>The controls in the order of the visual tree.</returns>
        public IEnumerable<TControl> FindVisible<TControl>() where TControl : Control
        {
            return control.GetVisualDescendants().OfType<TControl>().Where(descendant => descendant.IsEffectivelyVisible);
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="TextBlock" />.
    /// </summary>
    /// <param name="textBlock">The visible text.</param>
    extension(TextBlock textBlock)
    {
        /// <summary>
        ///     Gets the text, or the joined parts of a value with several colors.
        /// </summary>
        public string? VisibleText => textBlock.Inlines is { Count: > 0 } parts ? parts.Text : textBlock.Text;
    }

    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Gets the view model of the window.
        /// </summary>
        public MainViewModel ViewModel => (MainViewModel)window.DataContext!;

        /// <summary>
        ///     Gets the layout of the visible section.
        /// </summary>
        public SectionLayout Layout => window.FindVisible<SectionLayout>().Single();

        /// <summary>
        ///     Gets the open objects of the visible section.
        /// </summary>
        public InspectorViewModel Inspector => ((WorkspaceViewModel)window.ViewModel.GetSection(window.ViewModel.Section)).Inspector;

        /// <summary>
        ///     Finds the visible islands of the section and the panel below them.
        /// </summary>
        /// <returns>The places of the islands in the window, from the left one to the right one.</returns>
        public IReadOnlyList<Rect> FindIslands()
        {
            return window.FindVisible<Border>().Where(border => (border.Classes.Contains("island") && border.TemplatedParent is SectionLayout) || border == window.PanelIsland).Select(window.GetPlace).ToArray();
        }

        /// <summary>
        ///     Runs the layout until a condition is true.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
        {
            return ConnectedDesktop.WaitAsync(() =>
            {
                ConnectedDesktop.Settle();

                return condition();
            }, cancellationToken);
        }

        /// <summary>
        ///     Finds the place of a control.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <returns>The bounds in the coordinates of the window.</returns>
        public Rect GetPlace(Control control)
        {
            return new Rect(control.TranslatePoint(new Point(0, 0), window)!.Value, control.Bounds.Size);
        }

        /// <summary>
        ///     Finds the part of a control that its containers draw.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <returns>The bounds without the parts outside the containers that clip their content, in the coordinates of the window.</returns>
        public Rect GetVisiblePlace(Control control)
        {
            return control.GetVisualAncestors().OfType<Control>().Where(static container => container.ClipToBounds).Aggregate(window.GetPlace(control), (place, container) => place.Intersect(window.GetPlace(container)));
        }

        /// <summary>
        ///     Finds the rows of the visible tree in their own places.
        /// </summary>
        /// <returns>The controls of the rows. The parents at the top of the tree cover the other rows.</returns>
        public IEnumerable<TreeDataGridRow> FindTreeRows()
        {
            return window.FindVisible<TreeDataGridRow>().Where(static row => row.GetVisualParent() is TreeDataGridRowsPresenter rows && rows.Clip?.Bounds.Intersects(row.Bounds) != false);
        }

        /// <summary>
        ///     Finds the parents that the visible tree shows at its top.
        /// </summary>
        /// <returns>The controls of the rows from the top to the bottom.</returns>
        public IEnumerable<TreeDataGridRow> FindStickyTreeRows()
        {
            return window.FindVisible<TreeDataGridRow>().Where(static row => row.GetVisualParent() is not TreeDataGridRowsPresenter).OrderBy(row => window.GetPlace(row).Y);
        }

        /// <summary>
        ///     Finds the texts at the places of the visible bars.
        /// </summary>
        /// <returns>The texts that a person sees through a <see cref="Skeleton" />.</returns>
        public IReadOnlyList<string?> FindTextsUnderBars()
        {
            var bars = window.FindVisible<Skeleton>().Select(window.GetVisiblePlace).ToArray();

            return [..window.FindVisible<TextBlock>().Where(static text => text.Text?.Length > 0).Where(text => bars.Any(window.GetVisiblePlace(text).Intersects)).Select(static text => text.Text)];
        }

        /// <summary>
        ///     Opens a section and runs its layout.
        /// </summary>
        /// <param name="section">The section.</param>
        public void Open(Section section)
        {
            window.ViewModel.Section = section;
            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Changes the size and runs the layout.
        /// </summary>
        /// <param name="width">The width in device-independent pixels.</param>
        /// <param name="height">The height in device-independent pixels.</param>
        public void Resize(double width, double height)
        {
            window.Width = width;
            window.Height = height;
            ConnectedDesktop.Settle();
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
            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Opens the menu and waits for the end of its animation, which the islands follow.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task OpenMenuAsync(CancellationToken cancellationToken)
        {
            var closedStart = window.FindIslands()[0].X;
            var previousStart = closedStart;
            window.Drawer.IsOpen = true;

            return window.WaitAsync(() =>
            {
                var start = window.FindIslands()[0].X;
                var isComplete = start > closedStart && start.Equals(previousStart);
                previousStart = start;

                return isComplete;
            }, cancellationToken);
        }

        /// <summary>
        ///     Moves the pointer with the pressed left button.
        /// </summary>
        /// <param name="start">The place in the coordinates of the window.</param>
        /// <param name="distance">The distance to the place where the button is released.</param>
        public void Drag(Point start, Vector distance)
        {
            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + distance, RawInputModifiers.LeftMouseButton);
            window.MouseUp(start + distance, MouseButton.Left);
            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Moves the border between two parts of the window.
        /// </summary>
        /// <param name="splitter">The border.</param>
        /// <param name="distance">The distance, which can be longer than the possible way.</param>
        /// <param name="hasKeyboard"><see langword="true" /> to press the arrow keys; <see langword="false" /> to drag the border.</param>
        public void MoveSplitter(GridSplitter splitter, Vector distance, bool hasKeyboard)
        {
            if (!hasKeyboard)
            {
                window.Drag(window.GetPlace(splitter).Center, distance);
                return;
            }

            splitter.Focus();
            var key = distance.X < 0 ? PhysicalKey.ArrowLeft : distance.X > 0 ? PhysicalKey.ArrowRight : distance.Y < 0 ? PhysicalKey.ArrowUp : PhysicalKey.ArrowDown;

            for (var way = 0d; way < distance.Length; way += splitter.KeyboardIncrement)
            {
                window.Press(key);
            }
        }

        /// <summary>
        ///     Finds the visible header of a column.
        /// </summary>
        /// <param name="text">The text of the header.</param>
        /// <returns>The header.</returns>
        public DataGridColumnHeader FindHeader(string text)
        {
            return window.FindVisible<DataGridColumnHeader>().Single(header => header.Content as string == text);
        }

        /// <summary>
        ///     Clicks the header of a column.
        /// </summary>
        /// <param name="text">The text of the header.</param>
        /// <param name="count">The number of clicks.</param>
        public void ClickHeader(string text, int count = 1)
        {
            for (var click = 0; click < count; click++)
            {
                window.Drag(window.GetPlace(window.FindHeader(text)).Center, default);
            }
        }

        /// <summary>
        ///     Finds the role of a place in the frame of the window.
        /// </summary>
        /// <param name="point">The place in the coordinates of the window.</param>
        /// <returns>The role, which states whether the place moves the window.</returns>
        public WindowDecorationsElementRole GetRole(Point point)
        {
            var control = (Visual)window.InputHitTest(point)!;

            return control.GetSelfAndVisualAncestors().OfType<Control>().Select(WindowDecorationProperties.GetElementRole).FirstOrDefault(role => role is not WindowDecorationsElementRole.None);
        }
    }
}
