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

using Avalonia.Controls.Documents;
using LiveMarkdown.Avalonia;
using Markdig.Syntax.Inlines;
using Inline = Avalonia.Controls.Documents.Inline;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Shows the tag <c>br</c> as a line break and hides every other tag.
/// </summary>
internal sealed class LineBreakTagNode : InlineNode<HtmlInline>
{
    private readonly Run _run = new();

    /// <inheritdoc />
    public override Inline Inline => _run;

    /// <inheritdoc />
    protected override bool UpdateCore(DocumentNode documentNode, HtmlInline tag, in ObservableStringBuilderChangedEventArgs change, CancellationToken cancellationToken)
    {
        _run.Text = tag.Tag.Trim('<', '>', '/', ' ').Equals("br", StringComparison.OrdinalIgnoreCase) ? "\n" : string.Empty;

        return true;
    }
}
