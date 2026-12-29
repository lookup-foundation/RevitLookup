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
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ProMarkdown.Services;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Draws the notes of a release with <see cref="GitHubMarkdownPlugin" /> and with the font of the view.
/// </summary>
internal sealed class ReleaseNotesRenderController : IMarkdownRenderController
{
    /// <summary>
    ///     The difference between the size of a heading in the package and in the notes.
    /// </summary>
    /// <remarks>
    ///     The name of a release has the size 24, and a heading of the second level has the size 18.
    ///     The releases page of GitHub has the same proportion: 32 to 24.
    /// </remarks>
    private const double HeadingReduction = 2;

    /// <summary>
    ///     The distance between a list and its text in font sizes.
    /// </summary>
    /// <remarks>GitHub has the same distance: <c>padding-left: 2em</c>.</remarks>
    private const double ListIndent = 2;

    /// <summary>
    ///     The space between two items of a list in font sizes.
    /// </summary>
    /// <remarks>GitHub has the same space: <c>margin-top: .25em</c>.</remarks>
    private const double ItemSpacing = 0.25;

    /// <summary>
    ///     The width of the check box of a task with the space on both sides.
    /// </summary>
    /// <remarks>The box has the width 16 inside a column of 20. The remaining space between the box and the text is 6, as on GitHub.</remarks>
    private const double CheckBoxWidth = 24;

    private readonly IMarkdownRenderController _controller = MarkdownRenderingServices.CreateController(new GitHubMarkdownPlugin());

    /// <inheritdoc />
    public MarkdownRenderResult Render(MarkdownRenderRequest request)
    {
        var result = _controller.Render(request);

        // Only a heading has the font of the system
        foreach (var heading in result.Inlines.OfType<InlineUIContainer>().Select(static container => container.Child).OfType<TextBlock>().Where(static text => text.FontFamily == FontFamily.Default))
        {
            // TODO: Find the headings in another way when ProMarkdown draws them with the font of the control. Version 0.3.3 uses the font of the system.
            heading.FontFamily = request.Context.FontFamily;
            heading.FontSize -= HeadingReduction;
        }

        var metrics = new Typeface(request.Context.FontFamily).GlyphTypeface.Metrics;
        AlignListLines(result.Inlines, request.Context.FontSize, lineHeight: (double)metrics.LineSpacing / metrics.DesignEmHeight * request.Context.FontSize);
        AlignBaselines(result.Inlines, request.Context, metrics);
        ScrollTables(result.Inlines, request.Context.FontFamily);

        return result;
    }

    // The text has the marker in its padding, therefore each of its lines starts after the marker
    private static void AlignListLines(InlineCollection inlines, double fontSize, double lineHeight)
    {
        for (var index = 1; index < inlines.Count - 1; index++)
        {
            if (inlines[index] is not InlineUIContainer { Child: ListLineStart start }
                || inlines[index - 1] is not InlineUIContainer { Child: { } marker } markerContainer
                || inlines[index + 1] is not InlineUIContainer { Child: { } content } contentContainer)
            {
                continue;
            }

            markerContainer.Child = null!;
            contentContainer.Child = null!;
            inlines.RemoveRange(index, 2);

            var indent = start.Depth * ListIndent * fontSize;
            AlignMarker(marker, indent, lineHeight);
            if (content is SelectableTextBlock text)
            {
                text.Padding = new Thickness(indent, 0, 0, 0);
            }
            else
            {
                // A picture has the place of the text
                content.Margin = new Thickness(indent, content.Margin.Top, content.Margin.Right, content.Margin.Bottom);
            }


            // A second line of an item has only spaces in the place of the marker
            var isNextItem = index > 2 && inlines[index - 3] is InlineUIContainer { Child: Panel } && !(marker is SelectableTextBlock markerText && string.IsNullOrWhiteSpace(markerText.Inlines?.Text));
            inlines[index - 1] = new InlineUIContainer(new Panel { Margin = new Thickness(0, isNextItem ? ItemSpacing * fontSize : 0, 0, 0), Children = { marker, content } });
        }
    }

    // The marker and the text start at the same place, therefore the clipboard receives them as one line
    private static void AlignMarker(Control marker, double indent, double lineHeight)
    {
        marker.HorizontalAlignment = HorizontalAlignment.Left;
        marker.VerticalAlignment = VerticalAlignment.Top;

        switch (marker)
        {
            case SelectableTextBlock text:
                text.Width = indent;
                text.TextAlignment = TextAlignment.Right;
                break;
            case Panel { Children: [SelectableTextBlock hiddenText, CheckBox checkBox] }:
                // The hidden symbol can have a higher font than the text
                marker.Height = lineHeight;
                hiddenText.Width = indent;
                hiddenText.HorizontalAlignment = HorizontalAlignment.Left;
                hiddenText.Padding = new Thickness(indent - CheckBoxWidth, 0, 0, 0);
                checkBox.Margin = hiddenText.Padding;
                checkBox.MinHeight = 0;
                break;
        }
    }

    // TODO: Remove the baselines when ProMarkdown sets them. Version 0.3.3 places the lower edge of each text on the baseline, and the line is higher than its text.
    private static void AlignBaselines(InlineCollection inlines, MarkdownRenderContext context, FontMetrics metrics)
    {
        foreach (var line in inlines.OfType<InlineUIContainer>().Select(static container => container.Child!).Where(static child => child is SelectableTextBlock or Panel { Children: [_, SelectableTextBlock] }))
        {
            var fontSize = line is SelectableTextBlock text ? text.FontSize : context.FontSize;
            TextBlock.SetBaselineOffset(line, line.Margin.Top + (-(double)metrics.Ascent / metrics.DesignEmHeight * fontSize));
        }
    }

    // TODO: Remove the scrolling when ProMarkdown limits the width of a column. Version 0.3.3 divides the words of a narrow column into letters.
    private static void ScrollTables(InlineCollection inlines, FontFamily fontFamily)
    {
        var tables = inlines.OfType<InlineUIContainer>().SelectMany(static container => container.Child!.GetLogicalDescendants()).OfType<Grid>().Where(static grid => grid.ColumnDefinitions is { Count: > 0 } columns && columns.All(static column => column.Width.IsStar));
        foreach (var table in tables.ToArray())
        {
            if (table.Parent is not Decorator decorator)
            {
                continue;
            }

            foreach (var cell in table.Children.OfType<Border>())
            {
                var column = table.ColumnDefinitions[Grid.GetColumn(cell)];
                column.MinWidth = Math.Max(column.MinWidth, MeasureLongestWord(cell, fontFamily) + cell.Padding.Left + cell.Padding.Right + cell.BorderThickness.Right);
            }

            var minimumWidth = table.ColumnDefinitions.Sum(static column => column.MinWidth);
            table.Width = minimumWidth;
            var view = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
            view.SizeChanged += (_, eventArgs) => table.Width = Math.Max(eventArgs.NewSize.Width, minimumWidth);
            decorator.Child = view;
            view.Content = table;
        }
    }

    // Code continues on the next line at each character, as in a block of code
    private static double MeasureLongestWord(Border cell, FontFamily fontFamily)
    {
        var width = 0.0;
        foreach (var run in cell.GetLogicalDescendants().OfType<Run>().Where(run => run.FontFamily.Equals(fontFamily)))
        {
            using var layout = new TextLayout(run.Text, new Typeface(run.FontFamily, run.FontStyle, run.FontWeight), run.FontSize, foreground: null, textWrapping: TextWrapping.WrapWithOverflow, maxWidth: 1);
            width = Math.Max(width, Math.Ceiling(layout.WidthIncludingTrailingWhitespace));
        }

        return width;
    }
}
