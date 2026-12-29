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
    /// <summary>
    ///     The difference between the size of a heading in the package and in the notes.
    /// </summary>
    /// <remarks>
    ///     The name of a release has the size 24, and a heading of the second level has the size 18.
    ///     The releases page of GitHub has the same proportion: 32 to 24.
    /// </remarks>
    private const double HeadingReduction = 2;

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

        return result;
    }
}
