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
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Settings;

/// <summary>
///     Contains extension members for <see cref="MainWindow" /> to use the section Settings as a person.
/// </summary>
internal static class SettingsExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Finds the name of a page in the list of the settings.
        /// </summary>
        /// <param name="name">The name of the page.</param>
        /// <returns>The name, or <see langword="null" /> if the list doesn't show the page.</returns>
        public TextBlock? FindPageItem(string name)
        {
            return window.FindVisible<TreeView>().Single().FindVisible<TextBlock>().SingleOrDefault(text => text.Text == name);
        }

        /// <summary>
        ///     Opens a page of the settings and gives the keyboard focus to its name in the list.
        /// </summary>
        /// <param name="name">The name of the page.</param>
        public void OpenPage(string name)
        {
            window.Open(Section.Settings);

            if (window.FindPageItem(name) is null)
            {
                // The list shows the pages of the geometry after the page Geometry opens
                window.OpenPage("Geometry");
            }

            window.Click(window.FindPageItem(name)!);
        }
    }
}
