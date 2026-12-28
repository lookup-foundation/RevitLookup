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

using System.Collections;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.DB.Macros;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Visual;

namespace RevitLookup.Descriptors;

internal sealed class EnumerableDescriptor(IEnumerable collection) : Descriptor, IDescriptorEnumerator, IDescriptorConfigurator
{
    private bool? _isEmpty;

    /// <inheritdoc />
    public IEnumerator Enumerator => collection.GetEnumerator();

    /// <inheritdoc />
    public bool IsEmpty => _isEmpty ??= CheckIsEmpty();

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(IDisposable.Dispose)).Disable();
        configuration.Member(nameof(IEnumerable.GetEnumerator)).Resolve(Variants.Empty<IEnumerator>);
    }

    /// <summary>
    ///     Checks whether the collection contains no items.
    /// </summary>
    /// <remarks>The collections of the Revit API have no common interface with a count, and each enumerator creates an iterator inside Revit.</remarks>
    private bool CheckIsEmpty()
    {
        return collection switch
        {
            ICollection items => items.Count == 0,

            // Parameters
            ParameterSet items => items.IsEmpty,
            ParameterMap items => items.IsEmpty,
            FamilyParameterSet items => items.IsEmpty,

            // Elements
            ElementArray items => items.IsEmpty,
            ElementSet items => items.IsEmpty,
            CombinableElementArray items => items.IsEmpty,

            // Geometry
            CurveArray items => items.IsEmpty,
            CurveArrArray items => items.IsEmpty,
            FaceArray items => items.IsEmpty,
            EdgeArray items => items.IsEmpty,
            EdgeArrayArray items => items.IsEmpty,
            ReferenceArray items => items.IsEmpty,
            ReferenceArrayArray items => items.IsEmpty,
            DoubleArray items => items.IsEmpty,
            IntersectionResultArray items => items.IsEmpty,
            VertexIndexPairArray items => items.IsEmpty,
            GeomCombinationSet items => items.IsEmpty,

            // Categories
            CategorySet items => items.IsEmpty,
            CategoryNameMap items => items.IsEmpty,

            // Definitions
            DefinitionBindingMap items => items.IsEmpty,
            DefinitionGroups items => items.IsEmpty,

            // Views and documents
            ViewSet items => items.IsEmpty,
            DocumentSet items => items.IsEmpty,

            // Curve elements
            ModelCurveArray items => items.IsEmpty,
            ModelCurveArrArray items => items.IsEmpty,
            DetailCurveArray items => items.IsEmpty,
            SymbolicCurveArray items => items.IsEmpty,
            CurveByPointsArray items => items.IsEmpty,

            // Annotations
            DimensionSegmentArray items => items.IsEmpty,
            LeaderArray items => items.IsEmpty,

            // Project
            PhaseArray items => items.IsEmpty,
            ProjectLocationSet items => items.IsEmpty,
            GroupSet items => items.IsEmpty,

            // Shape editing
            SlabShapeVertexArray items => items.IsEmpty,
            SlabShapeCreaseArray items => items.IsEmpty,

            // Conceptual design
            ReferencePointArray items => items.IsEmpty,
            FormArray items => items.IsEmpty,

            // Curtain walls
            CurtainGridSet items => items.IsEmpty,
            MullionTypeSet items => items.IsEmpty,
            PanelTypeSet items => items.IsEmpty,

            // Families
            FamilyTypeSet items => items.IsEmpty,

            // MEP
            ConnectorSet items => items.IsEmpty,
            PlanTopologySet items => items.IsEmpty,
            PlanCircuitSet items => items.IsEmpty,
            SpaceSet items => items.IsEmpty,
            MEPBuildingConstructionSet items => items.IsEmpty,

            // Electrical
            VoltageTypeSet items => items.IsEmpty,
            WireTypeSet items => items.IsEmpty,
            WireSet items => items.IsEmpty,
            WireConduitTypeSet items => items.IsEmpty,
            DistributionSysTypeSet items => items.IsEmpty,
#if !REVIT2027_OR_GREATER
            InsulationTypeSet items => items.IsEmpty,
            TemperatureRatingTypeSet items => items.IsEmpty,
            WireSizeSet items => items.IsEmpty,
            WireMaterialTypeSet items => items.IsEmpty,
            GroundConductorSizeSet items => items.IsEmpty,
            CorrectionFactorSet items => items.IsEmpty,
#endif

            // Rendering
            AssetSet items => items.IsEmpty,
            CitySet items => items.IsEmpty,

            // Printing
            PaperSizeSet items => items.IsEmpty,
            PaperSourceSet items => items.IsEmpty,

            // Other
            HashSet<ElementId> items => items.Count == 0,
            HashSet<ElectricalSystem> items => items.Count == 0,
            MacroManager items => items.Count == 0,
            _ => !HasFirstItem()
        };
    }

    private bool HasFirstItem()
    {
        var enumerator = collection.GetEnumerator();
        using var disposable = enumerator as IDisposable;

        return enumerator.MoveNext();
    }
}
