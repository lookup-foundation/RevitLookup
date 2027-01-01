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

using Autodesk.Revit.DB;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Descriptors;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Inspection;
using RevitLookup.Playground.Revit.Model.Parameters;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Defines extensions for the emulated model.
/// </summary>
internal static class ModelExtensions
{
    private static readonly EmulatedPreviews Previews = new();
    private static readonly EmulatedUnits Units = new(new SampleSession(2027));

    /// <summary>
    ///     Defines extensions for <see cref="SampleElement" />.
    /// </summary>
    /// <param name="element">The element.</param>
    extension(SampleElement element)
    {
        /// <summary>
        ///     Gets the kind of the picture that shows the element.
        /// </summary>
        public PreviewKind? PreviewKind => Previews.GetPreviewKind(element.Descriptor);

        private Descriptor? Descriptor => SampleDescriptors.Default.GetDescriptor(element.Object);

        /// <summary>
        ///     Creates the data of the picture that shows the element.
        /// </summary>
        /// <param name="units">The units of the numbers.</param>
        /// <returns>The data, or <see langword="null" /> if no picture shows the element.</returns>
        public ObjectPreview? CreatePreview(ProjectUnits units)
        {
            return Previews.ReadPreview(element.Descriptor, new PreviewRequest<Document>(element.Document.Object, element.Document.Id, units.CreateConverter(), new GetPreviewRequest { ObjectId = string.Empty }));
        }

        /// <summary>
        ///     Gets a parameter.
        /// </summary>
        /// <param name="key">The name of the built-in parameter.</param>
        /// <returns>The parameter.</returns>
        public SampleParameter GetParameter(string key)
        {
            return element.Parameters.Single(parameter => parameter.Key == key);
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="ProjectUnits" />.
    /// </summary>
    /// <param name="units">The units.</param>
    extension(ProjectUnits units)
    {
        /// <summary>
        ///     Gets the units of a system.
        /// </summary>
        /// <param name="unitSystem">The system of the units.</param>
        /// <returns>The units.</returns>
        public static ProjectUnits Get(QuantityUnitSystem unitSystem)
        {
            return unitSystem is QuantityUnitSystem.Imperial ? ProjectUnits.Imperial : ProjectUnits.Metric;
        }

        /// <summary>
        ///     Converts a number to the contract.
        /// </summary>
        /// <param name="quantity">The number.</param>
        /// <returns>The number with its unit.</returns>
        public QuantityValue Convert(SampleQuantity quantity)
        {
            return units.CreateConverter().Convert(quantity.InternalValue, quantity.Kind);
        }

        /// <summary>
        ///     Converts the coordinates of a point to the contract.
        /// </summary>
        /// <param name="point">The point.</param>
        /// <returns>The coordinates with their unit.</returns>
        public IReadOnlyList<QuantityValue>? Convert(XYZ point)
        {
            return point.IsUnitLength() ? null : units.CreateConverter().ConvertCoordinates(point.X, point.Y, point.Z);
        }

        private QuantityConverter<Document> CreateConverter()
        {
            return new QuantityConverter<Document>(Units, document: null, units == ProjectUnits.Imperial ? QuantityUnitSystem.Imperial : QuantityUnitSystem.Metric);
        }
    }
}
