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

internal sealed class SchedulableFieldDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    private readonly SchedulableField _field;

    public SchedulableFieldDescriptor(SchedulableField field)
    {
        _field = field;
        Name = field.ParameterId == ElementId.InvalidElementId ? field.FieldType.ToString() : $"{field.FieldType}, {GetParameterName(field.ParameterId)}";
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(SchedulableField.Dispose)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(SchedulableField.GetName)).Resolve(context => _field.GetName(context));
    }

    /// <summary>
    ///     Returns the name of a built-in parameter or the ID of another parameter.
    /// </summary>
    /// <remarks>Revit returns the full name of a field only for a document, and a field has no reference to a document.</remarks>
    private static string GetParameterName(ElementId parameterId)
    {
#if REVIT2024_OR_GREATER
        var builtInParameter = (BuiltInParameter)parameterId.Value;
#else
        var builtInParameter = (BuiltInParameter)parameterId.IntegerValue;
#endif
        if (!Enum.IsDefined(builtInParameter))
        {
            return $"ID{parameterId}";
        }

        try
        {
            return LabelUtils.GetLabelFor(builtInParameter);
        }
        catch (Exception)
        {
            // Revit throws an exception if it finds no label for the parameter
            return builtInParameter.ToString();
        }
    }
}
