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
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Inspector.Values;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ContentTemplatesTests
{
    public static IEnumerable<Func<(FormattedValue Value, string Text)>> LongValues()
    {
        yield return () => (new LabelValue { Label = "Millimeters per degree Fahrenheit", Id = "autodesk.unit.unit:millimeters-1.0.1" }, "Millimeters per degree Fahrenheit");
        yield return () => (new PictureValue { Width = 1024, Height = 1024 }, "1024 × 1024 px");
    }

    [Test]
    [MethodDataSource(nameof(LongValues))]
    public async Task Build_NarrowPlace_EndsTextWithEllipsis(FormattedValue value, string text)
    {
        // Arrange
        var presenter = new ContentControl { Width = 80, Content = value };
        presenter.DataTemplates.AddRange(new ContentTemplates());
        var window = new Window { Content = presenter };

        // Act
        window.Show();
        ConnectedDesktop.Settle();

        // Assert
        var textBlock = window.FindVisible<TextBlock>().Single(block => block.Text == text);

        using (Assert.Multiple())
        {
            await Assert.That(textBlock.TextLayout.TextLines[0].HasCollapsed).IsTrue();
            await Assert.That(textBlock.Bounds.Right).IsLessThanOrEqualTo(80);
            await Assert.That(ToolTip.GetTip(textBlock)).IsEqualTo(text);
        }

        window.Close();
    }
}
