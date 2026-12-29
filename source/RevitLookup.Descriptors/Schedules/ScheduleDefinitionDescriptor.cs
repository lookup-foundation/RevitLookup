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

namespace RevitLookup.Descriptors.Schedules;

internal sealed class ScheduleDefinitionDescriptor(ScheduleDefinition scheduleDefinition) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ScheduleDefinition.Dispose)).Disable();
        configuration.Member(nameof(ScheduleDefinition.CanFilterByGlobalParameters)).Resolve(() => ForFields(scheduleDefinition.CanFilterByGlobalParameters));
        configuration.Member(nameof(ScheduleDefinition.CanFilterByParameterExistence)).Resolve(() => ForFields(scheduleDefinition.CanFilterByParameterExistence));
        configuration.Member(nameof(ScheduleDefinition.CanFilterBySubstring)).Resolve(() => ForFields(scheduleDefinition.CanFilterBySubstring));
        configuration.Member(nameof(ScheduleDefinition.CanFilterByValue)).Resolve(() => ForFields(scheduleDefinition.CanFilterByValue));
        configuration.Member(nameof(ScheduleDefinition.CanFilterByValuePresence)).Resolve(() => ForFields(scheduleDefinition.CanFilterByValuePresence));
        configuration.Member(nameof(ScheduleDefinition.CanSortByField)).Resolve(() => ForFields(scheduleDefinition.CanSortByField));
        configuration.Member(nameof(ScheduleDefinition.GetField)).Resolve(() => ForFields(scheduleDefinition.GetField));
        configuration.Member(nameof(ScheduleDefinition.GetFieldIndex)).Resolve(() => ForFields(scheduleDefinition.GetFieldIndex));
        configuration.Member(nameof(ScheduleDefinition.GetFieldId)).Resolve(() => Variants.ForRange(scheduleDefinition.GetFieldCount(), scheduleDefinition.GetFieldId));
        configuration.Member(nameof(ScheduleDefinition.GetFilter)).Resolve(() => Variants.ForRange(scheduleDefinition.GetFilterCount(), scheduleDefinition.GetFilter));
        configuration.Member(nameof(ScheduleDefinition.GetSortGroupField)).Resolve(() => Variants.ForRange(scheduleDefinition.GetSortGroupFieldCount(), scheduleDefinition.GetSortGroupField));
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(ScheduleDefinition.IsValidCategoryForEmbeddedSchedule)).Resolve(ResolveIsValidCategoryForEmbeddedSchedule);
        return;

        IVariant ResolveIsValidCategoryForEmbeddedSchedule(Document context)
        {
            var categories = context.Settings.Categories;
            var variants = Variants.Values<bool>(categories.Size);
            foreach (Category category in categories)
            {
                if (scheduleDefinition.IsValidCategoryForEmbeddedSchedule(category.Id))
                {
                    variants.Add(true, $"{category.Name}: {true}");
                }
            }

            return variants;
        }
    }

    private IVariant ForFields<TResult>(Func<ScheduleFieldId, TResult> resolve)
    {
        return Variants.ForEach(scheduleDefinition.GetFieldOrder().ToArray(), fieldId => scheduleDefinition.GetField(fieldId).GetName(), resolve);
    }
}
