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
using Markdig.Extensions.TaskLists;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using ProMarkdown.Services;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Shows a line break, a picture, the link of an issue, and the start of a list line as GitHub does.
/// </summary>
internal sealed partial class GitHubMarkdownPlugin : IMarkdownPlugin, IMarkdownParserPlugin, IMarkdownInlineRenderingPlugin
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
        registry.AddInlineRenderingPlugin(this);
    }

    /// <inheritdoc />
    public void Configure(MarkdownPipelineBuilder builder)
    {
        // The parser reads a tag on a separate line as a block of text
        builder.BlockParsers.TryRemove<HtmlBlockParser>();
        builder.DocumentProcessed += ReplaceInlines;
        builder.DocumentProcessed += MarkListLines;
    }

    /// <inheritdoc />
    public bool CanRender(Inline inline)
    {
        return inline is ListLineInline;
    }

    /// <inheritdoc />
    public bool TryRender(MarkdownInlineRenderingPluginContext context)
    {
        context.AddInlineControl(new ListLineStart(((ListLineInline)context.Inline).Depth));

        return true;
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

    // TODO: Remove the marks when ProMarkdown aligns the lines of a list item with its text. Version 0.3.3 starts the second line below the marker.
    private static void MarkListLines(MarkdownDocument document)
    {
        foreach (var paragraph in document.Descendants<ParagraphBlock>().ToArray())
        {
            if (paragraph is not { Parent: ListItemBlock item, Inline: { FirstChild: { } firstInline } text } || FindDepth(item) is not { } depth)
            {
                continue;
            }

            foreach (var lineBreak in text.OfType<LineBreakInline>().ToArray())
            {
                lineBreak.InsertAfter(new ListLineInline(depth));
            }

            if (firstInline is not TaskList task)
            {
                firstInline.InsertBefore(new ListLineInline(depth));
                continue;
            }

            if (task.NextSibling is LiteralInline literal)
            {
                literal.Content.TrimStart();
            }

            task.InsertAfter(new ListLineInline(depth));
        }
    }

    // A quote and an alert draw their content themselves
    private static int? FindDepth(ListItemBlock item)
    {
        var depth = 0;
        for (Block? block = item; block is not MarkdownDocument; block = block.Parent)
        {
            switch (block)
            {
                case ListItemBlock:
                    depth++;
                    break;
                case not ListBlock:
                    return null;
            }
        }

        return depth;
    }

    /// <summary>
    ///     Represents the start of a line in a list item.
    /// </summary>
    /// <param name="depth">The number of the lists that contain the item.</param>
    private sealed class ListLineInline(int depth) : LeafInline
    {
        /// <summary>
        ///     Gets the number of the lists that contain the item.
        /// </summary>
        public int Depth => depth;
    }
}
