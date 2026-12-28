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

using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Schedules;

internal sealed class ViewScheduleDescriptor(ViewSchedule viewSchedule) : ElementDescriptor(viewSchedule)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ViewSchedule.Dispose)).Disable();
        configuration.Member(nameof(ViewSchedule.RefreshData)).Disable();
        configuration.Member(nameof(ViewSchedule.GetStripedRowsColor)).Resolve(() => Variants.ForEnum<StripedRowPattern, Color>(viewSchedule.GetStripedRowsColor));
        configuration.Member(nameof(ViewSchedule.IsValidTextTypeId)).Resolve(ResolveIsValidTextTypeId);
        configuration.Member(nameof(ViewSchedule.IsValidCategoryForKeySchedule)).Resolve(() => Variants.ForCategories(viewSchedule.Document, ViewSchedule.IsValidCategoryForKeySchedule));
        configuration.Member(nameof(ViewSchedule.IsValidCategoryForMaterialTakeoff)).Resolve(() => Variants.ForCategories(viewSchedule.Document, ViewSchedule.IsValidCategoryForMaterialTakeoff));
        configuration.Member(nameof(ViewSchedule.IsValidCategoryForSchedule)).Resolve(() => Variants.ForCategories(viewSchedule.Document, ViewSchedule.IsValidCategoryForSchedule));
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForKeySchedule)).Resolve(ResolveGetDefaultNameForKeySchedule);
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForMaterialTakeoff)).Resolve(ResolveGetDefaultNameForMaterialTakeoff);
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForSchedule)).Resolve(ResolveGetDefaultNameForSchedule);
        configuration.Member(nameof(ViewSchedule.GetDefaultParameterNameForKeySchedule)).Resolve(ResolveGetDefaultParameterNameForKeySchedule);
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForKeynoteLegend)).Resolve(() => ViewSchedule.GetDefaultNameForKeynoteLegend(viewSchedule.Document));
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForNoteBlock)).Resolve(() => ViewSchedule.GetDefaultNameForNoteBlock(viewSchedule.Document));
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForRevisionSchedule)).Resolve(() => ViewSchedule.GetDefaultNameForRevisionSchedule(viewSchedule.Document));
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForSheetList)).Resolve(() => ViewSchedule.GetDefaultNameForSheetList(viewSchedule.Document));
        configuration.Member(nameof(ViewSchedule.GetDefaultNameForViewList)).Resolve(() => ViewSchedule.GetDefaultNameForViewList(viewSchedule.Document));
        configuration.Member(nameof(ViewSchedule.GetValidFamiliesForNoteBlock)).Resolve(() => ViewSchedule.GetValidFamiliesForNoteBlock(viewSchedule.Document));
#if REVIT2022_OR_GREATER
        configuration.Member(nameof(ViewSchedule.GetScheduleInstances)).Resolve(ResolveGetScheduleInstances);
        configuration.Member(nameof(ViewSchedule.GetSegmentHeight)).Resolve(() => Variants.ForRange(viewSchedule.GetSegmentCount(), viewSchedule.GetSegmentHeight));
#endif
        return;

        IVariant ResolveIsValidTextTypeId()
        {
            var textTypes = new FilteredElementCollector(viewSchedule.Document).WhereElementIsElementType().OfClass(typeof(TextNoteType)).ToArray();
            return Variants.ForEach(textTypes, static textType => textType.Name, textType => viewSchedule.IsValidTextTypeId(textType.Id));
        }

        IVariant ResolveGetDefaultNameForKeySchedule()
        {
            var categoryIds = ViewSchedule.GetValidCategoriesForKeySchedule().ToArray();
            return Variants.ForEach(categoryIds, GetCategoryName, categoryId => ViewSchedule.GetDefaultNameForKeySchedule(viewSchedule.Document, categoryId));
        }

        IVariant ResolveGetDefaultNameForMaterialTakeoff()
        {
            var categoryIds = ViewSchedule.GetValidCategoriesForMaterialTakeoff().ToArray();
            return Variants.ForEach(categoryIds, GetCategoryName, categoryId => ViewSchedule.GetDefaultNameForMaterialTakeoff(viewSchedule.Document, categoryId));
        }

        IVariant ResolveGetDefaultParameterNameForKeySchedule()
        {
            var areaCategoryId = new ElementId(BuiltInCategory.OST_Areas);
            var categoryIds = ViewSchedule.GetValidCategoriesForKeySchedule().Where(categoryId => categoryId != areaCategoryId).ToArray();
            return Variants.ForEach(categoryIds, GetCategoryName, categoryId => ViewSchedule.GetDefaultParameterNameForKeySchedule(viewSchedule.Document, categoryId));
        }

        IVariant ResolveGetDefaultNameForSchedule()
        {
            var areaCategoryId = new ElementId(BuiltInCategory.OST_Areas);
            var areaSchemes = new FilteredElementCollector(viewSchedule.Document).WhereElementIsNotElementType().OfClass(typeof(AreaScheme)).ToArray();
            var categoryIds = ViewSchedule.GetValidCategoriesForSchedule();
            var variants = Variants.Values<string>(categoryIds.Count + areaSchemes.Length);

            foreach (var categoryId in categoryIds)
            {
                if (categoryId != areaCategoryId)
                {
                    var name = ViewSchedule.GetDefaultNameForSchedule(viewSchedule.Document, categoryId);
                    variants.Add(name, $"{GetCategoryName(categoryId)}: {name}");
                    continue;
                }

                foreach (var areaScheme in areaSchemes)
                {
                    var name = ViewSchedule.GetDefaultNameForSchedule(viewSchedule.Document, categoryId, areaScheme.Id);
                    variants.Add(name, $"{GetCategoryName(categoryId)}, {areaScheme.Name}: {name}");
                }
            }

            return variants;
        }

        string GetCategoryName(ElementId categoryId)
        {
            return Category.GetCategory(viewSchedule.Document, categoryId)?.Name ?? $"ID{categoryId}";
        }
#if REVIT2022_OR_GREATER

        IVariant ResolveGetScheduleInstances()
        {
            // The index -1 returns the instances of the schedule without a split
            const int entireSchedule = -1;

            var indexes = Enumerable.Range(entireSchedule, viewSchedule.GetSegmentCount() + 1).ToArray();
            return Variants.ForEach(indexes, static index => index == entireSchedule ? "Entire schedule" : $"Segment {index}", viewSchedule.GetScheduleInstances);
        }
#endif
    }
}
