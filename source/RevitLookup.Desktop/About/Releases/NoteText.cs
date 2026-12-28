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
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Shows a block in the notes of a release with its bold names and its links.
/// </summary>
internal sealed partial class NoteText : TextBlock
{
    /// <summary>
    ///     Gets or sets the visible block.
    /// </summary>
    [GeneratedStyledProperty]
    public partial NoteBlock? Block { get; set; }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBlock);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BlockProperty)
        {
            Inlines = [.. Block?.Parts.Select(CreateInline) ?? []];
        }
    }

    private Inline CreateInline(NotePart part)
    {
        if (part.Link is null)
        {
            return new Run(part.Text) { FontWeight = part.IsStrong || Block!.IsHeading ? FontWeight.SemiBold : FontWeight.Normal };
        }

        var button = new HyperlinkButton
        {
            Content = part.Text,
            NavigateUri = part.Link,
            Padding = default,
            BorderThickness = default
        };
        ToolTip.SetTip(button, part.Link.AbsoluteUri);

        return new InlineUIContainer(button) { BaselineAlignment = BaselineAlignment.Center };
    }
}
