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
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

/// <summary>
///     Represents the content of the breadcrumbs and the pane in one frame.
/// </summary>
/// <param name="Step">The last name in the breadcrumbs, or an empty text.</param>
/// <param name="Title">The name of the object or the member in the pane, or an empty text.</param>
/// <param name="Picture">The type of the picture, or <see langword="null" />.</param>
/// <param name="Texts">The named values and the members with an exception.</param>
/// <param name="Positions">The names of the values and the members with their distances from the top of the pane.</param>
/// <param name="PictureBounds">The place of the frame around the picture, or <see langword="null" />.</param>
internal sealed record DetailsFrame(string Step, string Title, Type? Picture, string Texts, string Positions, Rect? PictureBounds)
{
    /// <summary>
    ///     Reads the content of a window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The content.</returns>
    public static DetailsFrame Create(MainWindow window)
    {
        var details = window.Inspector.Details;
        var texts = window.Details.FindVisible<TextBlock>().Where(text => text.DataContext is NamedValue or MemberRow).ToArray();

        return new DetailsFrame(
            window.Inspector.CurrentStep?.Target.Name ?? string.Empty,
            details.Content?.Title ?? string.Empty,
            details.Picture?.GetType(),
            string.Join("; ", texts.Select(text => text.Text)),
            string.Join("; ", texts.DistinctBy(text => text.DataContext).Select(text => $"{text.Text} {GetPosition(text).Y}")),
            window.Details.FindVisible<Control>().FirstOrDefault(IsFrame) is { } frame ? new Rect(GetPosition(frame), frame.Bounds.Size) : null);

        Point GetPosition(Control control)
        {
            return control.TranslatePoint(new Point(), window.Details)!.Value;
        }
    }

    private static bool IsFrame(Control control)
    {
        return control.Classes.Contains("picture") || control is ColorSwatch { DataContext: ColorPicture };
    }
}
