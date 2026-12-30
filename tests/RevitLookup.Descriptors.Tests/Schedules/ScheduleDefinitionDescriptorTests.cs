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

using TUnit.Assertions.Enums;

namespace RevitLookup.Descriptors.Tests.Schedules;

internal sealed class ScheduleDefinitionDescriptorTests : DocumentTest
{
    [Test]
    [Arguments(nameof(ScheduleDefinition.GetFieldId))]
    [Arguments(nameof(ScheduleDefinition.GetFilter))]
    [Arguments(nameof(ScheduleDefinition.GetSortGroupField))]
    public async Task Decompose_MemberWithIndex_NamesVariantsByFields(string member)
    {
        // Arrange
        var field = Change(() =>
        {
            var definition = ViewSchedule.CreateSchedule(Document, new ElementId(BuiltInCategory.OST_Walls)).Definition;
            var mark = definition.AddField(ScheduleFieldType.Instance, new ElementId(BuiltInParameter.ALL_MODEL_MARK));
            definition.AddFilter(new ScheduleFilter(mark.FieldId, ScheduleFilterType.Equal, "W-01"));
            definition.AddSortGroupField(new ScheduleSortGroupField(mark.FieldId));

            return mark;
        });

        // Act
        var variants = Decompose(field.Definition).GetVariants(member);

        // Assert
        await Assert.That(variants.Select(static variant => variant.Description!)).IsEquivalentTo([field.GetName()], CollectionOrdering.Matching);
    }
}
