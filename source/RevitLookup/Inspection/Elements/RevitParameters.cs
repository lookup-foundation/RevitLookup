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

using System.Globalization;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Inspection.Elements;

/// <summary>
///     Finds the parameters of elements and converts them to the contract.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal static class RevitParameters
{
    /// <summary>
    ///     Returns the parameters of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The parameters in the order of the Properties palette and then the ones that the palette doesn't show. The list is empty if Revit rejects the request.</returns>
    public static IReadOnlyList<Parameter> GetAll(Element element)
    {
        try
        {
            var visibleParameters = element.GetOrderedParameters();
            var visibleIds = new HashSet<ElementId>(visibleParameters.Select(static parameter => parameter.Id));

            return [..visibleParameters, ..element.Parameters.Cast<Parameter>().Where(parameter => !visibleIds.Contains(parameter.Id))];
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // The property with the parameters shows the exception among the members of the element
            return [];
        }
    }

    /// <summary>
    ///     Finds the parameter that a path selects.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The name of the <see cref="BuiltInParameter" />, the GUID, or the name of the parameter.</param>
    /// <returns>The parameter, or <see langword="null" /> if the element has no such parameter.</returns>
    /// <remarks>
    ///     A path contains the identifier of a built-in parameter and the name of another one.
    ///     If several parameters have the same name, the path of a shared parameter contains its GUID, therefore the name selects the parameter that has neither an identifier nor a GUID.
    ///     Without such a parameter, the name selects a shared one.
    /// </remarks>
    public static Parameter? Find(Element element, string key)
    {
        var parameter = CreateSearch(key).Invoke(element);
        if (parameter?.Definition.Name != key)
        {
            return parameter;
        }

        return element.GetParameters(key)
            .Where(static namedParameter => GetIdentifier(namedParameter.Definition) is null)
            .OrderBy(static namedParameter => namedParameter.IsShared)
            .FirstOrDefault() ?? parameter;
    }

    /// <summary>
    ///     Creates a function that finds a parameter in many elements.
    /// </summary>
    /// <param name="key">The name of the <see cref="BuiltInParameter" />, the GUID, or the name of the parameter.</param>
    /// <returns>The function, which returns <see langword="null" /> if the element has no such parameter.</returns>
    public static Func<Element, Parameter?> CreateSearch(string key)
    {
        var isBuiltInParameter = Enum.IsDefined(typeof(BuiltInParameter), key);
        var builtInParameter = Enum.TryParse<BuiltInParameter>(key, ignoreCase: true, out var parsedParameter) ? parsedParameter : BuiltInParameter.INVALID;
        var hasGuid = Guid.TryParse(key, out var guid);

        return FindParameter;

        Parameter? FindParameter(Element element)
        {
            if (hasGuid)
            {
                return element.get_Parameter(guid);
            }

            // The exact name of an identifier requires no search in the names of the element
            if (isBuiltInParameter)
            {
                return element.get_Parameter(builtInParameter);
            }

            if (element.LookupParameter(key) is { } namedParameter)
            {
                return namedParameter;
            }

            if (builtInParameter is not BuiltInParameter.INVALID)
            {
                return element.get_Parameter(builtInParameter);
            }

            return element.Parameters
                .Cast<Parameter>()
                .FirstOrDefault(parameter => parameter.Definition.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    ///     Describes the declaration of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="element">The element with the parameter.</param>
    /// <returns>The pending member without its value.</returns>
    public static InspectedMember Describe(Parameter parameter, Element element)
    {
        var definition = parameter.Definition;

        return new InspectedMember
        {
            Kind = MemberKind.Parameter,
            Name = definition.Name,
            Group = GetGroupName(definition),
            BuiltInParameter = GetIdentifier(definition),
            Guid = GetGuid(parameter, element),
            DeclaringType = element.GetType().ToString(),
            ReturnType = GetValueType(parameter.StorageType).ToString(),
            CanWrite = !parameter.IsReadOnly,
            State = MemberState.Pending
        };
    }

    /// <summary>
    ///     Reads the value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter of an element.</param>
    /// <param name="converter">The converter to the units of the response.</param>
    /// <returns>The value as an <see cref="InspectedValue" />, or the text, the number, or the ID that Revit stores.</returns>
    public static object Read(Parameter parameter, QuantityConverter converter)
    {
        if (!parameter.HasValue)
        {
            return CreateNull(parameter.StorageType is StorageType.String ? NullShape.Text : NullShape.Object);
        }

        return parameter.StorageType switch
        {
            StorageType.String => parameter.AsString() ?? (object)CreateNull(NullShape.Text),
            StorageType.Double => converter.Convert(parameter.AsDouble(), parameter.Definition) ?? (object)parameter.AsDouble(),
            // The text of a list or of a check box isn't a number
            StorageType.Integer when parameter.AsValueString() is { Length: > 0 } text && !double.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) => new EnumValue { Name = text, Text = text },
            StorageType.Integer => parameter.AsInteger(),
            StorageType.ElementId => parameter.AsElementId(),
            _ => CreateNull(NullShape.Object)
        };
    }

    private static NullValue CreateNull(NullShape shape)
    {
        return new NullValue { Shape = shape, Text = ValueText.Null };
    }

    private static string? GetIdentifier(Definition definition)
    {
        return definition is InternalDefinition { BuiltInParameter: not BuiltInParameter.INVALID and var builtInParameter } ? builtInParameter.ToString() : null;
    }

    private static Guid? GetGuid(Parameter parameter, Element element)
    {
        return parameter.IsShared && GetIdentifier(parameter.Definition) is null && element.GetParameters(parameter.Definition.Name).Count > 1 ? parameter.GUID : null;
    }

    private static string GetGroupName(Definition definition)
    {
#if REVIT2022_OR_GREATER
        return LabelUtils.GetLabelForGroup(definition.GetGroupTypeId());
#else
        return LabelUtils.GetLabelFor(definition.ParameterGroup);
#endif
    }

    private static Type GetValueType(StorageType storageType)
    {
        return storageType switch
        {
            StorageType.String => typeof(string),
            StorageType.Double => typeof(double),
            StorageType.Integer => typeof(int),
            StorageType.ElementId => typeof(ElementId),
            _ => typeof(object)
        };
    }
}
