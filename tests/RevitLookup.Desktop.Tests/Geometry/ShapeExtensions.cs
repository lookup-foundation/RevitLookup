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
using Avalonia.Controls.Primitives;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Testing.Timing;

namespace RevitLookup.Desktop.Tests.Geometry;

internal static class ShapeExtensions
{
    extension(ConnectedDesktop desktop)
    {
        public SampleElement Door => desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0];

        public IReadOnlyList<IReadOnlyList<(ShapePart Part, LayerStyle Style)>> VisibleShapes => desktop.Addin.Revit.Run(() => desktop.Addin.Revit.Session.Shapes.Select(static shape => shape.Drawing.Layers.Zip(shape.Styles, static (layer, style) => (layer.Part, style)).ToArray()).ToArray());

        public ShapeKindStyle GetKindStyle(ShapeKind kind)
        {
            return desktop.GetService<GeometryStyles>().Find(kind)!;
        }

        public async Task<LookupWindow> OpenPictureAsync(object item, CancellationToken cancellationToken)
        {
            var window = await desktop.RequestWindowAsync(cancellationToken, item);
            window.Resize(width: 1400, height: 860);
            await window.WaitForSummaryAsync(cancellationToken);
            await window.WaitForDetailsAsync(cancellationToken);

            return window;
        }

        public async Task<LookupWindow> ShowDoorAsync(CancellationToken cancellationToken)
        {
            var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
            window.Click(window.ShowButton);
            await desktop.WaitForShapesAsync(1, cancellationToken);

            return window;
        }

        public async Task WaitForShapesAsync(int count, CancellationToken cancellationToken)
        {
            var shapes = desktop.GetService<DrawnShapes>();

            await Polling.WaitUntilAsync(() => desktop.VisibleShapes.Count == count && shapes.Shapes.Count(static shape => shape.ErrorMessage is null) == count && desktop.Windows.All(static window => window.Inspector.Details.Picture is not GeometryPreviewViewModel { ApplyCommand.IsRunning: true }), cancellationToken);
            ConnectedDesktop.RunJobs();
        }
    }

    extension(ColorSet)
    {
        public static IReadOnlyList<ColorSet> All => [ColorSet.Light, ColorSet.Dark];
    }

    extension(LookupWindow window)
    {
        public ToggleButton ShowButton => window.FindVisible<GeometryPreview>().Single().FindVisible<ToggleButton>().Single();

        public Button? ShapesButton => window.FindVisible<DrawnShapesView>().Single().FindVisible<Button>().SingleOrDefault();

        public string? ShapesText => window.ShapesButton?.FindVisible<TextBlock>().Single(static textBlock => textBlock.Text?.EndsWith("in Revit", StringComparison.Ordinal) is true).Text;
    }
}
