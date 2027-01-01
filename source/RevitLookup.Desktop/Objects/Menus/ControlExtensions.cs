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
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using RevitLookup.Desktop.Objects.Copying;

namespace RevitLookup.Desktop.Objects.Menus;

/// <summary>
///     Contains extension members for <see cref="Control" />.
/// </summary>
internal static class ControlExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Control" />.
    /// </summary>
    /// <param name="control">The control with the rows.</param>
    extension(Control control)
    {
        /// <summary>
        ///     Puts a text on the clipboard.
        /// </summary>
        /// <param name="text">The text. An empty text and <see langword="null" /> preserve the content of the clipboard.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task CopyAsync(string? text)
        {
            if (!string.IsNullOrEmpty(text) && TopLevel.GetTopLevel(control)?.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(text);
            }
        }

        /// <summary>
        ///     Puts a text on the clipboard without a wait for the result.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <remarks>The application logs an exception of the clipboard.</remarks>
        public async void Copy(string text)
        {
            await control.CopyAsync(text);
        }

        /// <summary>
        ///     Puts the text of the selected rows on the clipboard without a wait for the result.
        /// </summary>
        /// <param name="commands">The commands on the selected objects.</param>
        /// <param name="format">The format, or <see langword="null" /> for the one of the key Ctrl+C.</param>
        /// <remarks>The application logs an exception of the clipboard.</remarks>
        public async void Copy(ISelectionCommands commands, CopyFormat? format)
        {
            await control.CopyAsync(await commands.CreateCopyTextAsync(format));
        }

        /// <summary>
        ///     Adds a handler for the clicks with the key Ctrl, which open a new window.
        /// </summary>
        /// <param name="handler">The function that opens the content of the button in a new window. It returns <see langword="false" /> for a button without such content.</param>
        public void AddNewWindowClickHandler(Func<Button, bool> handler)
        {
            var isNewWindowClick = false;

            control.AddHandler(InputElement.PointerReleasedEvent, (_, eventArgs) => isNewWindowClick = eventArgs.KeyModifiers is KeyModifiers.Control, RoutingStrategies.Tunnel);
            control.AddHandler(Button.ClickEvent, (_, eventArgs) =>
            {
                eventArgs.Handled = isNewWindowClick && eventArgs.Source is Button { Command: not null } button && handler(button);
                isNewWindowClick = false;
            }, RoutingStrategies.Bubble);
        }

        /// <summary>
        ///     Opens a page in the default browser.
        /// </summary>
        /// <param name="address">The address of the page.</param>
        public void OpenPage(Uri address)
        {
            _ = TopLevel.GetTopLevel(control)?.Launcher.LaunchUriAsync(address);
        }
    }
}
