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
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Menus;

/// <summary>
///     Contains extension members for <see cref="MainWindow" /> to use the context menus as a person.
/// </summary>
internal static class MenuExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Gets the texts of the visible menu with the keys, for example <c>Refresh (F5)</c>. A separator is an empty text.
        /// </summary>
        public IReadOnlyList<string> MenuTexts => window.FindVisible<Control>()
            .Where(control => control is MenuItem or Separator)
            .Select(control => control is MenuItem item ? $"{item.Header}{(item.FindVisible<TextBlock>().FirstOrDefault(text => text.Name == "PART_InputGestureText") is { Text.Length: > 0 } gesture ? $" ({gesture.Text})" : string.Empty)}" : string.Empty)
            .ToArray();

        /// <summary>
        ///     Clicks a control with the right button and waits for the menu.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task OpenMenuAsync(Control control, CancellationToken cancellationToken)
        {
            var place = window.GetPlace(control);
            var point = new Point(place.X + 80, place.Center.Y);
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Right);
            window.MouseUp(point, MouseButton.Right);

            await window.WaitForMenuAsync(cancellationToken);
        }

        /// <summary>
        ///     Waits until the menu is visible.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForMenuAsync(CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => window.FindVisible<MenuItem>().Any(), cancellationToken);
        }

        /// <summary>
        ///     Clicks a command of the visible menu.
        /// </summary>
        /// <param name="headers">The names of the items from the first level to the command.</param>
        public void ClickMenu(params ReadOnlySpan<string> headers)
        {
            foreach (var header in headers)
            {
                window.Click(window.FindVisible<MenuItem>().Last(item => (string?)item.Header == header));
            }
        }

        /// <summary>
        ///     Runs an operation and waits until it changes the clipboard.
        /// </summary>
        /// <param name="copy">The operation.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>
        ///     A task that represents the asynchronous operation.
        ///     The task result contains the copied text.
        /// </returns>
        public async Task<string> CopyAsync(Action copy, CancellationToken cancellationToken)
        {
            await window.Clipboard!.ClearAsync();
            copy();
            await window.WaitAsync(() => window.Clipboard!.TryGetTextAsync().Result is not null, cancellationToken);

            return (await window.Clipboard!.TryGetTextAsync())!;
        }
    }
}
