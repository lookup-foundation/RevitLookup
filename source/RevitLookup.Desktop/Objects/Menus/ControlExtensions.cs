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
using Avalonia.Input.Platform;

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
        ///     Opens a page in the default browser.
        /// </summary>
        /// <param name="address">The address of the page.</param>
        public void OpenPage(Uri address)
        {
            _ = TopLevel.GetTopLevel(control)?.Launcher.LaunchUriAsync(address);
        }
    }
}
