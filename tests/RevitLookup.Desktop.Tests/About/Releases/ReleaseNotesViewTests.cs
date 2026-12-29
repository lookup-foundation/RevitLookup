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
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.About.Releases;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ReleaseNotesViewTests
{
    [Test]
    public async Task Notes_EmulatedNotes_ShowsEachElement(CancellationToken cancellationToken)
    {
        // Act
        using var notes = new OpenNotes(EmulatedNotes.Create("1.1.0"));
        await notes.WaitAsync(() => !notes.Text.IsRendering, cancellationToken);

        // Assert
        var texts = notes.ReadTexts();
        using (Assert.Multiple())
        {
            await Assert.That(notes.Find<TextBlock>().Where(static text => text is { FontWeight: FontWeight.SemiBold, FontSize: not 13 }).Select(static text => text.FontSize)).IsEquivalentTo([20.0, 18, 16, 14, 12], CollectionOrdering.Matching).Because("the fifth level has the size of the text");
            await Assert.That(texts.Count(static text => text.TrimStart().StartsWith('•'))).IsEqualTo(7);
            await Assert.That(notes.Find<CheckBox>().Select(static checkBox => checkBox.IsChecked)).IsEquivalentTo(new bool?[] { true, false }, CollectionOrdering.Matching);
            await Assert.That(texts).Contains("Warning").And.Contains("C#");
            await Assert.That(notes.Find<Image>()).Count().IsEqualTo(2).Because("the tests have no network for the third picture");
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
        using var notes = new OpenNotes(CreatePicture(width: 96, height: 48));
        await notes.WaitAsync(() => notes.Find<Image>().Any(), cancellationToken);

        // Assert
        await Assert.That(notes.Find<Image>().Single().Bounds.Size).IsEqualTo(new Size(96, 48));
    }

    [Test]
    public async Task Notes_LargePicture_FitsWidth(CancellationToken cancellationToken)
    {
        // Act
        using var notes = new OpenNotes(CreatePicture(width: 1600, height: 200));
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

    private static string CreatePicture(int width, int height)
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(width, height));
        using var stream = new MemoryStream();
        bitmap.Save(stream, new PngBitmapEncoderOptions());

        return $"![Picture](data:image/png;base64,{Convert.ToBase64String(stream.ToArray())})";
    }

    /// <summary>
    ///     Represents a window with the notes of one release.
    /// </summary>
    private sealed class OpenNotes : IDisposable
    {
        private readonly ReleaseNotesView _view;

        public OpenNotes(string text, MarkdownImageOptions? imageOptions = null)
        {
            _view = new ReleaseNotesView { DataContext = new Release("1.0.0", text) };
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
