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
using Avalonia.Controls.Documents;
using Avalonia.Media;
using ProMarkdown.Services;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Draws the notes of a release with <see cref="GitHubMarkdownPlugin" /> and with the font of the view.
/// </summary>
internal sealed class ReleaseNotesRenderController : IMarkdownRenderController
{
    private readonly IMarkdownRenderController _controller = MarkdownRenderingServices.CreateController(new GitHubMarkdownPlugin());

    /// <inheritdoc />
    public MarkdownRenderResult Render(MarkdownRenderRequest request)
    {
        var result = _controller.Render(request);

        // TODO: Remove the loop when ProMarkdown draws a heading with the font of the control. Version 0.3.3 uses the font of the system.
        foreach (var text in result.Inlines.OfType<InlineUIContainer>().Select(static container => container.Child).OfType<TextBlock>().Where(static text => text.FontFamily == FontFamily.Default))
        {
            text.FontFamily = request.Context.FontFamily;
        }

        return result;
    }
}
