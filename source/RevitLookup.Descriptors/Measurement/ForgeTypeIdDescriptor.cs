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

using System.Reflection;

namespace RevitLookup.Descriptors.Measurement;

#if REVIT2024_OR_GREATER
internal sealed class ForgeTypeIdDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
#else
internal sealed class ForgeTypeIdDescriptor : Descriptor, IDescriptorConfigurator
#endif
{
    private readonly ForgeTypeId _typeId;

    public ForgeTypeIdDescriptor(ForgeTypeId typeId)
    {
        _typeId = typeId;
        Name = typeId.TypeId;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ForgeTypeId.Dispose)).Disable();
        configuration.Member(nameof(ForgeTypeId.Clear)).When(static parameters => parameters.Length == 0).Disable();

        configuration.Extension(nameof(LabelUtils.GetLabelForUnit)).Register(() => LabelUtils.GetLabelForUnit(_typeId));
        configuration.Extension(nameof(LabelUtils.GetLabelForSpec)).Register(() => LabelUtils.GetLabelForSpec(_typeId));
        configuration.Extension(nameof(LabelUtils.GetLabelForSymbol)).Register(() => LabelUtils.GetLabelForSymbol(_typeId));
        configuration.Extension(nameof(UnitUtils.IsUnit)).Register(() => UnitUtils.IsUnit(_typeId));
        configuration.Extension(nameof(UnitUtils.IsSymbol)).Register(() => UnitUtils.IsSymbol(_typeId));
        configuration.Extension(nameof(UnitUtils.GetAllUnits)).AsStatic().Register(UnitUtils.GetAllUnits);
        configuration.Extension(nameof(UnitUtils.GetTypeCatalogStringForSpec)).Register(() => UnitUtils.GetTypeCatalogStringForSpec(_typeId));
        configuration.Extension(nameof(UnitUtils.GetTypeCatalogStringForUnit)).Register(() => UnitUtils.GetTypeCatalogStringForUnit(_typeId));
        configuration.Extension(nameof(UnitUtils.GetValidUnits)).Register(() => UnitUtils.GetValidUnits(_typeId));
        configuration.Extension(nameof(UnitUtils.IsValidUnit)).Register(ResolveIsValidUnit);
        configuration.Extension(nameof(UnitUtils.Convert)).NotSupported();
        configuration.Extension(nameof(UnitUtils.ConvertFromInternalUnits)).NotSupported();
        configuration.Extension(nameof(UnitUtils.ConvertToInternalUnits)).NotSupported();
#if REVIT2022_OR_GREATER
        configuration.Extension(nameof(LabelUtils.GetLabelForGroup)).Register(() => LabelUtils.GetLabelForGroup(_typeId));
        configuration.Extension(nameof(LabelUtils.GetLabelForDiscipline)).Register(() => LabelUtils.GetLabelForDiscipline(_typeId));
        configuration.Extension(nameof(LabelUtils.GetLabelForBuiltInParameter)).Register(() => LabelUtils.GetLabelForBuiltInParameter(_typeId));
        configuration.Extension(nameof(ParameterUtils.IsBuiltInParameter)).Register(() => ParameterUtils.IsBuiltInParameter(_typeId));
        configuration.Extension(nameof(ParameterUtils.IsBuiltInGroup)).Register(() => ParameterUtils.IsBuiltInGroup(_typeId));
        configuration.Extension(nameof(ParameterUtils.GetBuiltInParameter)).Register(() => ParameterUtils.GetBuiltInParameter(_typeId));
        configuration.Extension(nameof(ParameterUtils.GetAllBuiltInParameters)).AsStatic().Register(ParameterUtils.GetAllBuiltInParameters);
        configuration.Extension(nameof(ParameterUtils.GetAllBuiltInGroups)).AsStatic().Register(ParameterUtils.GetAllBuiltInGroups);
        configuration.Extension(nameof(UnitUtils.IsMeasurableSpec)).Register(() => UnitUtils.IsMeasurableSpec(_typeId));
        configuration.Extension(nameof(UnitUtils.GetDiscipline)).Register(() => UnitUtils.GetDiscipline(_typeId));
        configuration.Extension(nameof(UnitUtils.GetAllDisciplines)).AsStatic().Register(UnitUtils.GetAllDisciplines);
        configuration.Extension(nameof(UnitUtils.GetAllMeasurableSpecs)).AsStatic().Register(UnitUtils.GetAllMeasurableSpecs);
        configuration.Extension(nameof(SpecUtils.IsSpec)).Register(() => SpecUtils.IsSpec(_typeId));
        configuration.Extension(nameof(SpecUtils.IsValidDataType)).Register(() => SpecUtils.IsValidDataType(_typeId));
        configuration.Extension(nameof(SpecUtils.GetAllSpecs)).AsStatic().Register(SpecUtils.GetAllSpecs);
#endif
#if REVIT2027_OR_GREATER
        configuration.Extension(nameof(ParameterUtils.DownloadParameterOptions)).Defer(() => ForCloudRegions(region => ParameterUtils.DownloadParameterOptions(_typeId, region)));
#elif REVIT2024_OR_GREATER
        configuration.Extension(nameof(ParameterUtils.DownloadParameterOptions)).Defer(() => ParameterUtils.DownloadParameterOptions(_typeId));
#endif
#if REVIT2026_OR_GREATER
        configuration.Extension(nameof(ParameterUtils.GetBuiltInParameterGroupTypeId)).Register(() => ParameterUtils.GetBuiltInParameterGroupTypeId(_typeId));
#endif
        return;

        IVariant ResolveIsValidUnit()
        {
#if REVIT2022_OR_GREATER
            var isMeasurableSpec = UnitUtils.IsMeasurableSpec(_typeId);
#else
            var isMeasurableSpec = UnitUtils.IsSpec(_typeId);
#endif
            if (!isMeasurableSpec)
            {
                return Variants.Empty<bool>();
            }

            var unitProperties = typeof(UnitTypeId).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly);
            return Variants.ForEach(unitProperties, static property => property.Name, property => UnitUtils.IsValidUnit(_typeId, (ForgeTypeId)property.GetValue(null)!));
        }
    }

#if REVIT2024_OR_GREATER

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
#if REVIT2027_OR_GREATER
        configuration.Extension(nameof(ParameterUtils.DownloadParameter)).Defer(context => ForCloudRegions(region => ParameterUtils.DownloadParameter(context, new ParameterDownloadOptions(), _typeId, region)));
        configuration.Extension(nameof(ParameterUtils.DownloadCompanyName)).Defer(context => ForCloudRegions(region => ParameterUtils.DownloadCompanyName(context, _typeId, region)));
#else
        configuration.Extension(nameof(ParameterUtils.DownloadParameter)).Defer(context => ParameterUtils.DownloadParameter(context, new ParameterDownloadOptions(), _typeId));
        configuration.Extension(nameof(ParameterUtils.DownloadCompanyName)).Defer(context => ParameterUtils.DownloadCompanyName(context, _typeId));
#endif
    }
#endif
#if REVIT2027_OR_GREATER

    private static IVariant ForCloudRegions<TResult>(Func<string, TResult> resolve)
    {
        var regions = ModelPathUtils.GetAllCloudRegions();
        var variants = Variants.Values<TResult>(regions.Count);
        foreach (var region in regions)
        {
            variants.Add(resolve(region), region);
        }

        return variants;
    }
#endif
}
