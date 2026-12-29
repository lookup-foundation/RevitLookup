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

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LiveMarkdown.Avalonia;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.About.Releases;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ReleaseNotesViewTests
{
    private static readonly Uri StylesAddress = new("avares://RevitLookup.Desktop/About/Releases/ReleaseNotesStyles.axaml");

    [Test]
    public async Task Text_EmulatedNotes_ShowsEachElement(CancellationToken cancellationToken)
    {
        // Act
        using var notes = await OpenNotes.ShowAsync(EmulatedNotes.Create("1.1.0"), cancellationToken);
        await WaitAsync(() => Find<MarkdownImage>(notes.View).All(static image => image.LoadState is AsyncImageLoadState.Loaded or AsyncImageLoadState.Failed), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Find<MarkdownHeading>(notes.View).Select(static heading => heading.Level)).IsEquivalentTo([1, 2, 3, 4, 5, 6], CollectionOrdering.Matching);
            await Assert.That(Find<MarkdownListMarker>(notes.View).Max(static marker => marker.Level)).IsEqualTo(2);
            await Assert.That(Find<MarkdownListMarker>(notes.View).Count(static marker => marker.IsOrdered)).IsEqualTo(5);
            await Assert.That(Find<CheckBox>(notes.View).Select(static checkBox => checkBox.IsChecked)).IsEquivalentTo(new bool?[] { true, false }, CollectionOrdering.Matching);
            await Assert.That(Find<MarkdownTableCell>(notes.View)).Count().IsEqualTo(12);
            await Assert.That(Find<MarkdownQuote>(notes.View)).Count().IsEqualTo(2);
            await Assert.That(Find<MarkdownAlert>(notes.View).SelectMany(Find<TextBlock>).First().Text).IsEqualTo("Warning");
            await Assert.That(Find<CodeBlock>(notes.View).Select(static block => $"{block.Language}")).IsEquivalentTo(["csharp"]);
            await Assert.That(Find<MarkdownImage>(notes.View).Select(static image => image.LoadState)).IsEquivalentTo([AsyncImageLoadState.Loaded, AsyncImageLoadState.Failed, AsyncImageLoadState.Loaded], CollectionOrdering.Matching).Because("the tests have no network");
            await Assert.That(Find<MarkdownThematicBreak>(notes.View)).HasSingleItem();
        }
    }

    [Test]
    [Arguments("First<br>Second")]
    [Arguments("First<br/>Second")]
    [Arguments("First</br>Second")]
    [Arguments("First\nSecond")]
    public async Task Text_LineBreak_HasTwoLines(string text, CancellationToken cancellationToken)
    {
        // Act
        using var notes = await OpenNotes.ShowAsync(text, cancellationToken);

        // Assert
        await Assert.That(Find<MarkdownTextBlock>(notes.View).Single().TextLayout.TextLines).Count().IsEqualTo(2);
    }

    [Test]
    [Arguments("https://github.com/lookup-foundation/RevitLookup/issues/12", "#12")]
    [Arguments("https://github.com/lookup-foundation/RevitLookup/pull/12", "#12")]
    [Arguments("[Name](https://github.com/lookup-foundation/RevitLookup/issues/12)", "Name")]
    [Arguments("https://github.com/lookup-foundation/RevitLookup", "https://github.com/lookup-foundation/RevitLookup")]
    public async Task Text_Link_HasTextOfGitHub(string text, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        using var notes = await OpenNotes.ShowAsync(text, cancellationToken);
        notes.View.SelectAll();
        notes.View.Copy();
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(await notes.Window.Clipboard!.TryGetTextAsync()).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments("![Picture]({0})")]
    [Arguments("<img width=\"96\" alt=\"Picture\" src=\"{0}\" />")]
    public async Task Text_PictureFromNetwork_ShowsIt(string format, CancellationToken cancellationToken)
    {
        // Arrange
        using var server = new PictureServer();

        // Act
        using var notes = await OpenNotes.ShowAsync(string.Format(CultureInfo.InvariantCulture, format, server.Address), cancellationToken);
        await WaitAsync(() => Find<MarkdownImage>(notes.View).Single().LoadState is AsyncImageLoadState.Loaded, cancellationToken);
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(Find<Image>(notes.View).Single().Bounds.Width).IsGreaterThan(0);
    }

    [Test]
    [Arguments("![Description of the picture](https://example.com/picture.png)")]
    [Arguments("<img width=\"96\" alt=\"Description of the picture\" src=\"https://example.com/picture.png\" />")]
    [Arguments("<img src=\"https://example.com/picture.png\" alt=\"Description of the picture\">")]
    public async Task Text_UnavailablePicture_ShowsItsDescription(string text, CancellationToken cancellationToken)
    {
        // Act
        using var notes = await OpenNotes.ShowAsync(text, cancellationToken);
        await WaitAsync(() => Find<MarkdownImage>(notes.View).Single().LoadState is AsyncImageLoadState.Failed, cancellationToken);
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(Find<MarkdownImage>(notes.View).SelectMany(Find<TextBlock>).Select(static textBlock => $"{textBlock.Text}")).IsEquivalentTo(["Description of the picture"]);
    }

    [Test]
    public async Task Copy_SelectedNotes_PutsTextOnClipboard(CancellationToken cancellationToken)
    {
        // Arrange
        using var notes = await OpenNotes.ShowAsync("**First** paragraph\n\nSecond paragraph", cancellationToken);

        // Act
        notes.View.SelectAll();
        notes.View.Copy();
        Dispatcher.UIThread.RunJobs();

        // Assert
        var text = await notes.Window.Clipboard!.TryGetTextAsync();
        await Assert.That(text).Contains("First paragraph").And.Contains("Second paragraph");
    }

    private static async Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static IEnumerable<TControl> Find<TControl>(Control control) where TControl : Control
    {
        return control.GetVisualDescendants().OfType<TControl>();
    }

    /// <summary>
    ///     Represents a window with the notes of one release.
    /// </summary>
    private sealed class OpenNotes : IDisposable
    {
        private OpenNotes(string text)
        {
            View = new ReleaseNotesView { Text = text };
            Window = new Window { Styles = { new StyleInclude(StylesAddress) { Source = StylesAddress } }, Content = View };
            Window.Show();
        }

        public ReleaseNotesView View { get; }

        public Window Window { get; }

        public static async Task<OpenNotes> ShowAsync(string text, CancellationToken cancellationToken)
        {
            var notes = new OpenNotes(text);
            await WaitAsync(() => Find<MarkdownTextBlock>(notes.View).Any(), cancellationToken);

            return notes;
        }

        public void Dispose()
        {
            Window.Close();
        }
    }
}
