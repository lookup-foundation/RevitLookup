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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ProMarkdown.Controls;
using ProMarkdown.Services;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About.Releases;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.About.Releases;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ReleaseNotesViewTests
{
    /// <summary>
    ///     The notes with every Markdown element that they can contain.
    /// </summary>
    public const string EachElement = """
                                      # First level

                                      Text with **bold**, *italic*, ~~removed~~ words, and `code`.<br>Second line

                                      ![Large picture](LargePicture)

                                      ## Second level

                                      - Item
                                          - Nested item
                                      - [Link](https://example.com)

                                      ### Third level

                                      1. First
                                      2. Second

                                      #### Fourth level

                                      - [x] First
                                      - [x] Second
                                      - [ ] Third

                                      ##### Fifth level

                                      | Left | Right |
                                      |:-----|------:|
                                      | Text | 10    |

                                      ###### Sixth level

                                      > Quote

                                      > [!WARNING]
                                      > Text

                                      ```csharp
                                      var names = walls.Select(wall => wall.Name);
                                      ```

                                      ![Small picture](SmallPicture)

                                      ---
                                      """;

    [Test]
    public async Task Notes_EachElement_ShowsIt(CancellationToken cancellationToken)
    {
        // Act
        using var notes = new OpenNotes(EachElement.Replace("(LargePicture)", $"({CreatePictureAddress(width: 1600, height: 900)})", StringComparison.Ordinal).Replace("(SmallPicture)", $"({CreatePictureAddress(width: 96, height: 48)})", StringComparison.Ordinal));
        await notes.WaitAsync(() => !notes.Text.IsRendering, cancellationToken);

        // Assert
        var texts = notes.ReadTexts();
        using (Assert.Multiple())
        {
            await Assert.That(notes.Find<TextBlock>().Where(static text => text is { FontWeight: FontWeight.SemiBold, FontSize: not 13 }).Select(static text => text.FontSize)).IsEquivalentTo([20.0, 18, 16, 14, 12], CollectionOrdering.Matching).Because("the fifth level has the size of the text");
            await Assert.That(texts.Count(static text => text.TrimStart().StartsWith('•'))).IsEqualTo(3);
            await Assert.That(notes.Find<CheckBox>().Select(static checkBox => checkBox.IsChecked)).IsEquivalentTo(new bool?[] { true, true, false }, CollectionOrdering.Matching);
            await Assert.That(texts).Contains("Warning").And.Contains("C#");
            await Assert.That(notes.Find<Image>()).Count().IsEqualTo(2);
            await Assert.That(texts.Where(static text => text.Contains('<', StringComparison.Ordinal))).IsEmpty();
        }
    }

    [Test]
    [Arguments("First<br>Second")]
    [Arguments("First<br/>Second")]
    [Arguments("First</br>Second")]
    [Arguments("First\nSecond")]
    [Arguments("| First<br>Second |\n|---|")]
    public async Task Notes_LineBreak_HasTwoLines(string text)
    {
        // Act
        using var notes = new OpenNotes(text);

        // Assert
        var lines = notes.Find<SelectableTextBlock>().Where(static line => line.Inlines is { Count: > 0 }).ToArray();
        await Assert.That(lines.Select(OpenNotes.ReadText)).IsEquivalentTo(["First", "Second"], CollectionOrdering.Matching);
        await Assert.That(notes.GetPlace(lines[1]).Top).IsGreaterThan(notes.GetPlace(lines[0]).Top);
    }

    [Test]
    [Arguments("- {0}\n- {0}")]
    [Arguments("9. {0}\n10. {0}")]
    [Arguments("- [ ] {0}\n- [x] {0}")]
    [Arguments("- Parent\n  - {0}")]
    [Arguments("- First<br>{0}")]
    public async Task Notes_LongListItem_StartsEachLineAtSamePlace(string format)
    {
        // Act
        using var notes = new OpenNotes(string.Format(CultureInfo.InvariantCulture, format, string.Join(' ', Enumerable.Repeat("[text](https://example.com)", 100))));

        // Assert
        var text = notes.Find<SelectableTextBlock>().Last(static text => text.TextLayout.TextLines.Count > 1);
        var place = notes.GetPlace(text);
        using (Assert.Multiple())
        {
            await Assert.That(text.Padding.Left).IsGreaterThan(0).Because("the marker is in the padding of the text");
            await Assert.That(text.TextLayout.TextLines.Select(static line => line.Start).Distinct()).IsEquivalentTo([0.0]);
            await Assert.That(place.Right).IsLessThanOrEqualTo(notes.GetPlace(notes.Text).Right);

            notes.Window.MouseMove(new Point(place.Left + text.Padding.Left + 4, place.Bottom - 4));
            await Assert.That($"{notes.Text.Cursor}").IsEqualTo(nameof(StandardCursorType.Hand)).Because("the last line starts with a link");
        }
    }

    [Test]
    [Arguments("- Text<br>![Picture]({0})")]
    [Arguments("- Text<br/>\n  ![Picture]({0})")]
    [Arguments("- Text\n\n  ![Picture]({0})")]
    [Arguments("1. Parent\n   - Text<br>![Picture]({0})")]
    public async Task Notes_PictureInListItem_IsBelowText(string format, CancellationToken cancellationToken)
    {
        // Arrange
        using var server = new PictureServer();

        // Act
        using var notes = new OpenNotes(string.Format(CultureInfo.InvariantCulture, format, server.Address), MarkdownImageOptions.Default);
        await notes.WaitAsync(() => notes.Find<Image>().Any(static image => image.Source is not null), cancellationToken);

        // Assert
        var text = notes.Find<SelectableTextBlock>().Single(static text => OpenNotes.ReadText(text).Trim() is "Text");
        var card = notes.Find<Image>().Single().FindAncestorOfType<Border>()!;
        await Assert.That(notes.GetPlace(card).Left).IsEqualTo(notes.GetPlace(text).Left + text.Padding.Left).Within(1);
        await Assert.That(notes.GetPlace(card).Right).IsLessThanOrEqualTo(notes.GetPlace(notes.Text).Right);
    }

    [Test]
    public async Task Notes_Task_AlignsCheckBoxWithFirstLine()
    {
        // Act
        using var notes = new OpenNotes("- [x] Text");

        // Assert
        var box = notes.GetPlace(notes.Find<Border>().Single(static border => border.Name is "NormalRectangle"));
        var text = notes.Find<SelectableTextBlock>().Single(static text => OpenNotes.ReadText(text) is "Text");
        using (Assert.Multiple())
        {
            await Assert.That(box.Center.Y).IsEqualTo(notes.GetPlace(text).Top + (text.TextLayout.TextLines[0].Height / 2)).Within(1);
            await Assert.That(notes.GetPlace(text).Left + text.Padding.Left - box.Right).IsBetween(4, 8);
        }
    }

    [Test]
    public async Task Notes_LineBreak_HasDistanceOfWrappedLine()
    {
        // Act
        using var notes = new OpenNotes($"First<br>Second<br>{string.Join(' ', Enumerable.Repeat("text", 100))}");

        // Assert
        var places = notes.Find<SelectableTextBlock>().Where(static text => text.Inlines is { Count: > 0 } && text is not MarkdownTextBlock).Select(notes.GetPlace).ToArray();
        var wrappedText = notes.Find<SelectableTextBlock>().Single(static text => text is not MarkdownTextBlock && text.TextLayout.TextLines.Count > 1);
        await Assert.That(places[1].Top - places[0].Top).IsEqualTo(wrappedText.TextLayout.TextLines[0].Height).Within(0.5);
    }

    [Test]
    [Arguments(2, false)]
    [Arguments(12, true)]
    public async Task Notes_Table_PreservesWordsOfNarrowColumn(int columnCount, bool isScrollable)
    {
        // Arrange
        var row = $"|{string.Concat(Enumerable.Repeat("Parameter value|", columnCount))}";

        // Act
        using var notes = new OpenNotes($"{row}\n|{string.Concat(Enumerable.Repeat("---|", columnCount))}\n{row}");

        // Assert
        var view = notes.Find<ScrollViewer>().Single();
        var cells = notes.Find<SelectableTextBlock>().Where(static text => OpenNotes.ReadText(text) is "Parameter value").ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(cells).Count().IsEqualTo(columnCount * 2);
            await Assert.That(cells.Max(static cell => cell.TextLayout.TextLines.Count)).IsLessThanOrEqualTo(2);
            await Assert.That(view.Extent.Width > view.Viewport.Width).IsEqualTo(isScrollable);
            await Assert.That(notes.GetPlace(view).Right).IsLessThanOrEqualTo(notes.GetPlace(notes.Text).Right);
        }
    }

    [Test]
    public async Task Copy_List_PutsMarkersOnClipboard()
    {
        // Arrange
        using var notes = new OpenNotes("- First\n- Second\n  1. Third\n\n- [x] Fourth");

        // Act
        await notes.CopyAsync();

        // Assert
        var lines = (await notes.Window.Clipboard!.TryGetTextAsync())!.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        await Assert.That(lines.Select(static line => line.Trim())).IsEquivalentTo(["• First", "• Second", "1. Third", "☑ Fourth"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("First<br>Second")]
    [Arguments("<img src=\"https://example.com/picture.png\">")]
    [Arguments("https://github.com/lookup-foundation/RevitLookup/issues/12")]
    public async Task Notes_Code_PreservesText(string code)
    {
        // Act
        using var notes = new OpenNotes($"`{code}`\n\n```\n{code}\n```");

        // Assert
        await Assert.That(notes.ReadTexts().Count(text => text == code)).IsEqualTo(2);
    }

    [Test]
    [Arguments("https://github.com/lookup-foundation/RevitLookup/issues/12", "#12")]
    [Arguments("https://github.com/lookup-foundation/RevitLookup/pull/12", "#12")]
    [Arguments("[Name](https://github.com/lookup-foundation/RevitLookup/issues/12)", "Name")]
    [Arguments("https://github.com/lookup-foundation/RevitLookup", "https://github.com/lookup-foundation/RevitLookup")]
    public async Task Notes_Link_HasTextOfGitHub(string text, string expectedText)
    {
        // Arrange
        using var notes = new OpenNotes(text);

        // Act
        await notes.CopyAsync();
        var place = notes.GetPlace(notes.Find<SelectableTextBlock>().Last());
        notes.Window.MouseMove(new Point(place.Left + 4, place.Center.Y));

        // Assert
        await Assert.That(await notes.Window.Clipboard!.TryGetTextAsync()).IsEqualTo(expectedText);
        await Assert.That($"{notes.Text.Cursor}").IsEqualTo(nameof(StandardCursorType.Hand)).Because("the control opens the link under the pointer");
    }

    [Test]
    [Arguments("![Picture]({0})")]
    [Arguments("<img width=\"96\" alt=\"Picture\" src=\"{0}\" />")]
    [Arguments("- Text<br/>\n  <img width=\"96\" alt=\"Picture\" src=\"{0}\" />")]
    public async Task Notes_PictureFromNetwork_ShowsIt(string format, CancellationToken cancellationToken)
    {
        // Arrange
        using var server = new PictureServer();

        // Act
        using var notes = new OpenNotes(string.Format(CultureInfo.InvariantCulture, format, server.Address), MarkdownImageOptions.Default);
        await notes.WaitAsync(() => notes.Find<Image>().Any(), cancellationToken);

        // Assert
        await Assert.That(notes.Find<Image>().Single().Bounds.Width).IsGreaterThan(0);
        await Assert.That(notes.ReadTexts()).Contains("Picture");
    }

    [Test]
    public async Task Notes_SmallPicture_HasItsSize(CancellationToken cancellationToken)
    {
        // Act
        using var notes = new OpenNotes($"![Picture]({CreatePictureAddress(width: 96, height: 48)})");
        await notes.WaitAsync(() => notes.Find<Image>().Any(), cancellationToken);

        // Assert
        await Assert.That(notes.Find<Image>().Single().Bounds.Size).IsEqualTo(new Size(96, 48));
    }

    [Test]
    public async Task Notes_LargePicture_FitsWidth(CancellationToken cancellationToken)
    {
        // Act
        using var notes = new OpenNotes($"![Picture]({CreatePictureAddress(width: 1600, height: 200)})");
        await notes.WaitAsync(() => notes.Find<Image>().Any(), cancellationToken);

        // Assert
        var size = notes.Find<Image>().Single().Bounds.Size;
        await Assert.That(size.Width).IsLessThan(notes.Text.Bounds.Width);
        await Assert.That(size.AspectRatio).IsEqualTo(8).Within(0.1);
    }

    [Test]
    [Arguments("![Description of the picture](https://example.com/picture.png)")]
    [Arguments("<img width=\"96\" alt=\"Description of the picture\" src=\"https://example.com/picture.png\" />")]
    [Arguments("<img src=\"https://example.com/picture.png\" alt=\"Description of the picture\">")]
    public async Task Notes_UnavailablePicture_ShowsDescriptionAndAddress(string text, CancellationToken cancellationToken)
    {
        // Act
        using var notes = new OpenNotes(text);
        await notes.WaitAsync(() => !notes.Text.IsRendering, cancellationToken);

        // Assert
        await Assert.That(notes.ReadTexts()).Contains("Description of the picture").And.Contains("https://example.com/picture.png");
        await Assert.That(notes.Find<Image>()).IsEmpty();
    }

    [Test]
    [Arguments(true, "Unable to load image (the server returned error 404).")]
    [Arguments(false, "Unable to load image (the connection failed).")]
    public async Task Notes_FailedPicture_ShowsReadableCause(bool isServerRunning, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var server = new PictureServer();
        var address = $"{server.Address}/missing";
        if (!isServerRunning)
        {
            server.Dispose();
        }

        // Act
        using var notes = new OpenNotes($"![Picture]({address})", MarkdownImageOptions.Default);
        await notes.WaitAsync(() => notes.ReadTexts().Any(static text => text.StartsWith("Unable", StringComparison.Ordinal)), cancellationToken);

        // Assert
        await Assert.That(notes.ReadTexts()).Contains(expectedText);
    }

    [Test]
    public async Task Notes_Heading_HasFontOfWindow()
    {
        // Act
        using var notes = new OpenNotes("# Heading\n\nText");

        // Assert
        var fonts = notes.Find<SelectableTextBlock>().Select(static text => text.FontFamily).ToArray();
        await Assert.That(fonts).Count().IsEqualTo(2);
        await Assert.That(fonts.Distinct()).IsEquivalentTo([notes.Window.FontFamily]);
    }

    [Test]
    public async Task Copy_SelectedNotes_PutsTextOnClipboard()
    {
        // Arrange
        using var notes = new OpenNotes("**First** paragraph\n\nSecond paragraph");
        var canCopyWithoutSelection = notes.Text.CopySelectionCommand.CanExecute(parameter: null);

        // Act
        await notes.CopyAsync();

        // Assert
        await Assert.That(canCopyWithoutSelection).IsFalse();
        await Assert.That(await notes.Window.Clipboard!.TryGetTextAsync()).Contains("First paragraph").And.Contains("Second paragraph");
    }

    private static string CreatePictureAddress(int width, int height)
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(width, height));
        using var stream = new MemoryStream();
        bitmap.Save(stream, new PngBitmapEncoderOptions());

        return $"data:image/png;base64,{Convert.ToBase64String(stream.ToArray())}";
    }

    /// <summary>
    ///     Represents a window with the notes of one release.
    /// </summary>
    private sealed class OpenNotes : IDisposable
    {
        private readonly ReleaseNotesView _view;

        public OpenNotes(string text, MarkdownImageOptions? imageOptions = null)
        {
            _view = new ReleaseNotesView { DataContext = new Release(new UpdateRelease { Name = "1.0.0", Notes = text, PublishedAt = DateTimeOffset.UnixEpoch, PageUrl = "https://example.com/1.0.0" }) };
            if (imageOptions is not null)
            {
                Text.ImageOptions = imageOptions;
            }

            Window = new Window { FontFamily = new FontFamily("fonts:Inter#Inter"), Content = new ScrollViewer { Content = _view }, Width = 800, Height = 600 };
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public MarkdownTextBlock Text => _view.FindControl<MarkdownTextBlock>("NotesText")!;

        public Window Window { get; }

        public static string ReadText(TextBlock block)
        {
            return block.Inlines is { Count: > 0 } inlines ? string.Concat(inlines.Select(ReadInline)) : $"{block.Text}";
        }

        public IEnumerable<TControl> Find<TControl>() where TControl : Control
        {
            return Text.GetVisualDescendants().OfType<TControl>();
        }

        public IReadOnlyList<string> ReadTexts()
        {
            return [.. Find<TextBlock>().Select(ReadText).Where(static text => text.Length > 0)];
        }

        public Rect GetPlace(Visual visual)
        {
            return new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(Window)!.Value);
        }

        public async Task CopyAsync()
        {
            Text.SelectAllCommand.Execute(parameter: null);
            Text.CopySelectionCommand.Execute(parameter: null);
            await Task.Yield();
            Dispatcher.UIThread.RunJobs();
        }

        public async Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
        {
            while (!condition())
            {
                await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
                Dispatcher.UIThread.RunJobs();
            }

            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose()
        {
            Window.Close();
        }

        private static string ReadInline(Inline inline)
        {
            return inline switch
            {
                Run run => $"{run.Text}",
                Span span => string.Concat(span.Inlines.Select(ReadInline)),
                _ => string.Empty
            };
        }
    }
}
