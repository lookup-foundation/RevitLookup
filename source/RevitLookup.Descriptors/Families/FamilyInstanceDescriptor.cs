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

using Autodesk.Revit.DB.Analysis;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB.Structure.StructuralSections;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Families;

internal sealed class FamilyInstanceDescriptor(FamilyInstance familyInstance) : ElementDescriptor(familyInstance)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(FamilyInstance.Dispose)).Disable();
        configuration.Member("Room").When(static parameters => parameters.Length == 1).Resolve(() => ResolveRooms(familyInstance.get_Room));
        configuration.Member("FromRoom").When(static parameters => parameters.Length == 1).Resolve(() => ResolveRooms(familyInstance.get_FromRoom));
        configuration.Member("ToRoom").When(static parameters => parameters.Length == 1).Resolve(() => ResolveRooms(familyInstance.get_ToRoom));
        configuration.Member(nameof(FamilyInstance.GetOriginalGeometry)).Resolve(() => ResolveGeometry(familyInstance.GetOriginalGeometry, computeReferences: false));
        configuration.Member(nameof(FamilyInstance.GetReferences)).Resolve(ResolveGetReferences);

        ConfigureFramingExtensions(configuration);
        ConfigureAdaptiveComponentExtensions(configuration);
        ConfigureMassExtensions(configuration);

        configuration.Extension(nameof(InstanceVoidCutUtils.IsVoidInstanceCuttingElement)).NotSupported();
        configuration.Extension(nameof(InstanceVoidCutUtils.GetElementsBeingCut)).NotSupported();
        configuration.Extension(nameof(StructuralSectionUtils.GetStructuralSection)).Register(() => StructuralSectionUtils.GetStructuralSection(familyInstance.Document, familyInstance.Id));
        configuration.Extension(nameof(StructuralSectionUtils.GetStructuralElementDefinitionData)).Register(ResolveGetStructuralElementDefinitionData);
        return;

        IVariant ResolveRooms(Func<Phase, Room?> resolve)
        {
            var variants = Variants.Values<Room>(familyInstance.Document.Phases.Size);
            foreach (Phase phase in familyInstance.Document.Phases)
            {
                try
                {
                    variants.Add(resolve(phase), phase.Name);
                }
                catch (Exception)
                {
                    // Revit rejects a phase in which the instance doesn't exist
                }
            }

            return variants;
        }

        IVariant ResolveGetReferences()
        {
            return Variants.Values<IList<Reference>>(12)
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.Back), "Back")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.Bottom), "Bottom")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.StrongReference), "Strong reference")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.WeakReference), "Weak reference")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.Front), "Front")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.Left), "Left")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.Right), "Right")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.Top), "Top")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.CenterElevation), "Center elevation")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.CenterFrontBack), "Center front back")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.CenterLeftRight), "Center left right")
                .Add(familyInstance.GetReferences(FamilyInstanceReferenceType.NotAReference), "Not a reference");
        }

        StructuralElementDefinitionData? ResolveGetStructuralElementDefinitionData()
        {
            StructuralSectionUtils.GetStructuralElementDefinitionData(familyInstance.Document, familyInstance.Id, out var data);
            return data;
        }
    }

    private void ConfigureFramingExtensions(IMemberConfigurator configuration)
    {
        configuration.Extension("CanFlipFramingEnds").Register(() => StructuralFramingUtils.CanFlipEnds(familyInstance));
        configuration.Extension("IsFramingJoinAllowedAtEnd").Register(() => ForFramingEnds(end => StructuralFramingUtils.IsJoinAllowedAtEnd(familyInstance, end)));
        configuration.Extension("CanSetFramingEndReference").Register(() => ForFramingEnds(end => StructuralFramingUtils.CanSetEndReference(familyInstance, end)));
        configuration.Extension("GetFramingEndReference").Register(() => ForFramingEnds(end => StructuralFramingUtils.GetEndReference(familyInstance, end)));
        configuration.Extension("AllowFramingJoinAtEnd").Map(nameof(StructuralFramingUtils.AllowJoinAtEnd)).NotSupported();
        configuration.Extension("DisallowFramingJoinAtEnd").Map(nameof(StructuralFramingUtils.DisallowJoinAtEnd)).NotSupported();
        configuration.Extension("FlipFramingEnds").Map(nameof(StructuralFramingUtils.FlipEnds)).NotSupported();
        configuration.Extension("IsFramingEndReferenceValid").Map(nameof(StructuralFramingUtils.IsEndReferenceValid)).NotSupported();
        configuration.Extension("RemoveFramingEndReference").Map(nameof(StructuralFramingUtils.RemoveEndReference)).NotSupported();
        configuration.Extension("SetFramingEndReference").Map(nameof(StructuralFramingUtils.SetEndReference)).NotSupported();
    }

    private void ConfigureAdaptiveComponentExtensions(IMemberConfigurator configuration)
    {
        var isAdaptiveComponentInstance = SafeEvaluate(() => AdaptiveComponentInstanceUtils.IsAdaptiveComponentInstance(familyInstance));
        configuration.Extension(nameof(AdaptiveComponentInstanceUtils.IsAdaptiveComponentInstance)).Register(() => isAdaptiveComponentInstance);
        if (isAdaptiveComponentInstance)
        {
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.GetInstancePlacementPointElementRefIds)).Register(() => AdaptiveComponentInstanceUtils.GetInstancePlacementPointElementRefIds(familyInstance));
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.GetInstancePointElementRefIds)).Register(() => AdaptiveComponentInstanceUtils.GetInstancePointElementRefIds(familyInstance));
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.GetInstanceShapeHandlePointElementRefIds)).Register(() => AdaptiveComponentInstanceUtils.GetInstanceShapeHandlePointElementRefIds(familyInstance));
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.HasAdaptiveFamilySymbol)).Register(() => AdaptiveComponentInstanceUtils.HasAdaptiveFamilySymbol(familyInstance));
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.IsInstanceFlipped)).Register(() => AdaptiveComponentInstanceUtils.IsInstanceFlipped(familyInstance));
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.MoveAdaptiveComponentInstance)).NotSupported();
            configuration.Extension("SetAdaptiveInstanceFlipped").Map(nameof(AdaptiveComponentInstanceUtils.SetInstanceFlipped)).NotSupported();
        }
    }

    private void ConfigureMassExtensions(IMemberConfigurator configuration)
    {
        // Only Revit 2023 marks the class as obsolete
#pragma warning disable CS0618
        var isMassFamilyInstance = SafeEvaluate(() => MassLevelData.IsMassFamilyInstance(familyInstance.Document, familyInstance.Id));
        configuration.Extension(nameof(MassLevelData.IsMassFamilyInstance)).Register(() => isMassFamilyInstance);
#pragma warning restore CS0618
        if (isMassFamilyInstance)
        {
            configuration.Extension("GetMassGrossFloorArea").Register(() => MassInstanceUtils.GetGrossFloorArea(familyInstance.Document, familyInstance.Id));
            configuration.Extension("GetMassGrossSurfaceArea").Register(() => MassInstanceUtils.GetGrossSurfaceArea(familyInstance.Document, familyInstance.Id));
            configuration.Extension("GetMassGrossVolume").Register(() => MassInstanceUtils.GetGrossVolume(familyInstance.Document, familyInstance.Id));
            configuration.Extension("GetMassJoinedElementIds").Register(() => MassInstanceUtils.GetJoinedElementIds(familyInstance.Document, familyInstance.Id));
            configuration.Extension(nameof(MassInstanceUtils.GetMassLevelDataIds)).Register(() => MassInstanceUtils.GetMassLevelDataIds(familyInstance.Document, familyInstance.Id));
            configuration.Extension(nameof(MassInstanceUtils.GetMassLevelIds)).Register(() => MassInstanceUtils.GetMassLevelIds(familyInstance.Document, familyInstance.Id));
            configuration.Extension("AddMassLevelData").Map(nameof(MassInstanceUtils.AddMassLevelDataToMassInstance)).NotSupported();
            configuration.Extension("RemoveMassLevelData").Map(nameof(MassInstanceUtils.RemoveMassLevelDataFromMassInstance)).NotSupported();
        }
    }

    private static IVariant ForFramingEnds<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach([0, 1], static end => $"End {end}", resolve);
    }
}
