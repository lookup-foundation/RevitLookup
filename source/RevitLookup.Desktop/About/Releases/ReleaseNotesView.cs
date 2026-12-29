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

using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Data.Converters;
using Humanizer;
using LiveMarkdown.Avalonia;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Shows the notes of a release.
/// </summary>
internal sealed partial class ReleaseNotesView : MarkdownRenderer
{
    static ReleaseNotesView()
    {
        MarkdownNode.Register<LineBreakTagNode>();
    }

    /// <summary>
    ///     Gets the converter from the kind of an alert to its title, for example from <c>WARNING</c> to <c>Warning</c>.
    /// </summary>
    public static FuncValueConverter<string?, string?> AlertTitleConverter { get; } = new(static kind => kind?.Transform(To.LowerCase, To.SentenceCase));

    [GeneratedRegex("""<img\b(?=[^>]*?\bsrc="(?<source>[^"]+)")(?:(?=[^>]*?\balt="(?<description>[^"]*)"))?[^>]*>""")]
    private static partial Regex ImageTagPattern { get; }

    [GeneratedRegex(@"(?<![(<\[\w])https://github\.com/\S+/(?:issues|pull)/(?<number>\d+)")]
    private static partial Regex IssuePattern { get; }

    /// <summary>
    ///     Gets or sets the notes in Markdown.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Text { get; set; }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(MarkdownRenderer);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty)
        {
            // GitHub inserts an uploaded picture as a tag and shows the address of an issue as its number
            var text = ImageTagPattern.Replace(Text ?? string.Empty, "![${description}](${source})");
            MarkdownBuilder = new ObservableStringBuilder(IssuePattern.Replace(text, "[#${number}]($0)"));
        }
    }
}
