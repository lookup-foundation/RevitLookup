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
using Markdig;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using ProMarkdown.Services;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Shows a line break, a picture, and the link of an issue as GitHub does.
/// </summary>
internal sealed partial class GitHubMarkdownPlugin : IMarkdownPlugin, IMarkdownParserPlugin
{
    [GeneratedRegex(@"^</?br\s*/?>$", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakPattern { get; }

    [GeneratedRegex("""^<img\b(?=.*?\bsrc="(?<source>[^"]+)")(?:(?=.*?\balt="(?<description>[^"]*)"))?""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex PicturePattern { get; }

    [GeneratedRegex(@"^https://github\.com/\S+/(?:issues|pull)/(?<number>\d+)$")]
    private static partial Regex IssuePattern { get; }

    /// <inheritdoc />
    public void Register(MarkdownPluginRegistry registry)
    {
        registry.AddParserPlugin(this);
    }

    /// <inheritdoc />
    public void Configure(MarkdownPipelineBuilder builder)
    {
        // The parser reads a tag on a separate line as a block of text
        builder.BlockParsers.TryRemove<HtmlBlockParser>();
        builder.DocumentProcessed += ReplaceInlines;
    }

    // TODO: Remove both tags and the change of the parsers when ProMarkdown draws the tags. Version 0.3.3 shows them as text.
    private static void ReplaceInlines(MarkdownDocument document)
    {
        foreach (var inline in document.Descendants<Inline>().ToArray())
        {
            switch (inline)
            {
                case HtmlInline tag when LineBreakPattern.IsMatch(tag.Tag):
                    tag.ReplaceBy(new LineBreakInline { IsHard = true });
                    break;
                case HtmlInline tag when PicturePattern.Match(tag.Tag) is { Success: true } picture:
                    tag.ReplaceBy(new LinkInline(picture.Groups["source"].Value, string.Empty) { IsImage = true }.AppendChild(new LiteralInline(picture.Groups["description"].Value)));
                    break;
                case LinkInline { IsAutoLink: true, FirstChild: { } address } link when IssuePattern.Match(link.Url!) is { Success: true } issue:
                    address.ReplaceBy(new LiteralInline($"#{issue.Groups["number"].Value}"));
                    break;
            }
        }
    }
}
