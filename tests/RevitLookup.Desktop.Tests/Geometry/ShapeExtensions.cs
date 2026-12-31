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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Desktop.Tests.Geometry;

/// <summary>
///     Contains extension members for <see cref="ConnectedDesktop" /> and <see cref="MainWindow" /> to draw geometry in Revit as a person.
/// </summary>
internal static class ShapeExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="ConnectedDesktop" />.
    /// </summary>
    /// <param name="desktop">The window process.</param>
    extension(ConnectedDesktop desktop)
    {
        /// <summary>
        ///     Gets the first door, which has a bounding box as its picture.
        /// </summary>
        public SampleElement Door => desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0];

        /// <summary>
        ///     Gets the last colors of the layers of each shape in Revit.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<(ShapePart Part, LayerLook Look)>> VisibleShapes => desktop.Addin.Revit.Run(() => desktop.Addin.Revit.Session.Shapes.Select(static shape => shape.Drawing.Layers.Zip(shape.Looks, static (layer, look) => (layer.Part, look)).ToArray()).ToArray());

        /// <summary>
        ///     Gets the look of a kind in the settings.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The look.</returns>
        public ShapeOptions GetOptions(ShapeKind kind)
        {
            return desktop.GetService<GeometryOptions>().Find(kind)!;
        }

        /// <summary>
        ///     Opens an object and waits for its picture and all texts of its details.
        /// </summary>
        /// <param name="item">The object.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>
        ///     A task that represents the asynchronous operation.
        ///     The task result contains the main window.
        /// </returns>
        public async Task<MainWindow> OpenPictureAsync(object item, CancellationToken cancellationToken)
        {
            var window = await desktop.RequestWindowAsync(cancellationToken, item);
            window.Resize(width: 1400, height: 860);
            await window.WaitForSummaryAsync(cancellationToken);
            await window.WaitForDetailsAsync(cancellationToken);

            return window;
        }

        /// <summary>
        ///     Opens the first door and draws its box in Revit.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>
        ///     A task that represents the asynchronous operation.
        ///     The task result contains the main window.
        /// </returns>
        public async Task<MainWindow> ShowDoorAsync(CancellationToken cancellationToken)
        {
            var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
            window.Click(window.ShowButton);
            await desktop.WaitForShapesAsync(1, cancellationToken);

            return window;
        }

        /// <summary>
        ///     Waits until Revit and the windows have a number of shapes and no request is active.
        /// </summary>
        /// <param name="count">The number.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task WaitForShapesAsync(int count, CancellationToken cancellationToken)
        {
            var shapes = desktop.GetService<DrawnShapes>();

            await ConnectedDesktop.WaitAsync(() => desktop.VisibleShapes.Count == count && shapes.Shapes.Count(static shape => shape.ErrorMessage is null) == count && desktop.Windows.All(static window => window.Inspector.Details.Picture is not GeometryPreviewViewModel { ApplyCommand.IsRunning: true }), cancellationToken);
            ConnectedDesktop.Settle();
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Gets the button that draws the geometry in Revit.
        /// </summary>
        public ToggleButton ShowButton => window.FindVisible<GeometryPreview>().Single().FindVisible<ToggleButton>().Single();

        /// <summary>
        ///     Gets the button with the number of the shapes, or <see langword="null" /> if Revit draws no shape.
        /// </summary>
        public Button? ShapesButton => window.FindVisible<DrawnShapesView>().Single().FindVisible<Button>().SingleOrDefault();

        /// <summary>
        ///     Gets the text on the button with the number of the shapes.
        /// </summary>
        public string? ShapesText => window.ShapesButton?.FindVisible<TextBlock>().Single(static textBlock => textBlock.Text?.EndsWith("in Revit", StringComparison.Ordinal) is true).Text;
    }
}
