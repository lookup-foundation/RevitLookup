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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Paths;

namespace RevitLookup.Desktop.Copying;

/// <summary>
///     Represents a C# expression that returns a value of Revit in an add-in.
/// </summary>
/// <remarks>
///     <para>The expression starts from the nearest object that the Revit API finds without another object, for example an element by its ID. The variables <c>doc</c>, <c>app</c>, and <c>uiapp</c> contain the document and the applications.</para>
///     <para>The code imports the namespaces <c>Autodesk.Revit.DB</c>, <c>Autodesk.Revit.UI</c>, and <c>System.Linq</c>.</para>
/// </remarks>
internal sealed record CodeExpression
{
    private const string CategoryType = "Autodesk.Revit.DB.Category";
    private const string DocumentType = "Autodesk.Revit.DB.Document";
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";
    private const string ElementType = "Autodesk.Revit.DB.Element";
    private const string ObjectType = "System.Object";
    private const string ReflectedType = "System.RuntimeType";

    private static readonly string[] IndexedCollections = ["System.Collections.Generic.IList`1", "System.Collections.Generic.IReadOnlyList`1", "System.Collections.Generic.List`1", "System.Collections.ObjectModel.Collection`1", "System.Collections.ObjectModel.ObservableCollection`1", "System.Collections.ObjectModel.ReadOnlyCollection`1"];

    private CodeExpression(string text, string type)
    {
        Text = text;
        Type = type;
    }

    /// <summary>
    ///     Gets the text of the expression.
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///     Gets the full name of the type that the compiler knows.
    /// </summary>
    /// <remarks>The object can be an instance of a derived type.</remarks>
    public string Type { get; }

    /// <summary>
    ///     Gets the collection whose enumerator the expression returns, or <see langword="null" /> if the expression returns another value.
    /// </summary>
    private CodeExpression? EnumeratedCollection { get; init; }

    /// <summary>
    ///     Creates the expression that finds an object without another one.
    /// </summary>
    /// <param name="inspectedObject">The object.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The expression, or <see langword="null" /> if only a member of another object returns the object.</returns>
    public static CodeExpression? CreateStart(InspectedObject inspectedObject, string revitVersion)
    {
        return inspectedObject switch
        {
            { Path: "Document" } => new CodeExpression("doc", DocumentType),
            { Path: "Application" } => new CodeExpression("app", "Autodesk.Revit.ApplicationServices.Application"),
            { Path: "UIApplication" } => new CodeExpression("uiapp", "Autodesk.Revit.UI.UIApplication"),
            { Path: "PerformanceAdviser" } => new CodeExpression("PerformanceAdviser.GetPerformanceAdviser()", "Autodesk.Revit.DB.PerformanceAdviser"),
            _ when FindKey(inspectedObject.Path, "Commands") is { } command => new CodeExpression($"RevitCommandId.LookupPostableCommandId(PostableCommand.{command})", "Autodesk.Revit.UI.RevitCommandId"),
            _ when FindKey(inspectedObject.Path, "Schemas") is { } schema => new CodeExpression($"Autodesk.Revit.DB.ExtensibleStorage.Schema.Lookup(new System.Guid(\"{schema}\"))", "Autodesk.Revit.DB.ExtensibleStorage.Schema"),
            _ => CreateElement(inspectedObject.Path, revitVersion)
        };
    }

    /// <summary>
    ///     Creates the expression that returns the value of a member.
    /// </summary>
    /// <param name="owner">The expression of the object with the member, or <see langword="null" /> if the object has none.</param>
    /// <param name="ownerObject">The object with the member.</param>
    /// <param name="member">The member.</param>
    /// <param name="isHidden"><see langword="true" /> if a derived type has another member with the same name; otherwise, <see langword="false" />.</param>
    /// <returns>
    ///     The expression, or <see langword="null" /> if a call of the member requires arguments or other classes don't see the member.
    ///     An extension of RevitLookup and an event also have no expression.
    /// </returns>
    /// <remarks>The expression of a parameter returns the <c>Parameter</c>, because the storage type determines the method that reads its value.</remarks>
    public static CodeExpression? CreateMember(CodeExpression? owner, InspectedObject ownerObject, InspectedMember member, bool isHidden)
    {
        if (member.Kind is MemberKind.Parameter)
        {
            return owner?.Convert(ownerObject, ElementType) is { } element ? new CodeExpression($"{element.Text}.{FormatParameter(member)}", "Autodesk.Revit.DB.Parameter") : null;
        }

        if (member is not { Kind: MemberKind.Property or MemberKind.Method or MemberKind.Field, HasParameters: false } || member.Has(MemberAttribute.Private) || TypeName.HasTypeParameter(member.ReturnType) || member.ReturnType.EndsWith('*'))
        {
            return null;
        }

        var call = member.Kind is MemberKind.Method ? $"{member.Name}()" : member.Name;
        if (member.Has(MemberAttribute.Static))
        {
            return new CodeExpression($"{TypeName.FormatCode(member.DeclaringType)}.{call}", member.ReturnType);
        }

        var target = isHidden ? owner?.Cast(member.DeclaringType) : owner?.Convert(ownerObject, member.DeclaringType);

        return target is null ? null : new CodeExpression($"{target.Text}.{call}", member.ReturnType) { EnumeratedCollection = member.IsEnumerator ? target : null };
    }

    /// <summary>
    ///     Creates the expression that returns an item of the collection.
    /// </summary>
    /// <param name="index">The position in the collection.</param>
    /// <param name="collection">The collection, or <see langword="null" /> if only its declared type is known.</param>
    /// <returns>The expression, or <see langword="null" /> if the compiler doesn't know that the type is a collection.</returns>
    public CodeExpression? CreateItem(int index, InspectedObject? collection)
    {
        // LINQ accepts only the collection, and its enumerator returns the same items
        if (EnumeratedCollection is not null)
        {
            return EnumeratedCollection.CreateItem(index, collection: null);
        }

        var position = index.ToString(CultureInfo.InvariantCulture);

        if (Type.EndsWith("[]", StringComparison.Ordinal))
        {
            return new CodeExpression($"{Text}[{position}]", Type[..^2]);
        }

        if (Type.StartsWith("System.Collections.", StringComparison.Ordinal) && Type.IndexOf('[') is > 0 and var argumentStart)
        {
            var definition = Type[..argumentStart];
            var itemType = Type[(argumentStart + 1)..^1];

            return !definition.EndsWith("`1", StringComparison.Ordinal) ? null
                : new CodeExpression(IndexedCollections.Contains(definition) ? $"{Text}[{position}]" : $"{Text}.ElementAt({position})", itemType);
        }

        var target = collection is null || collection.Type == Type ? this : Cast(collection.Type);

        // The items of an old collection can have different types, and only the base type of all objects is safe for each of them
        return target.Type is ObjectType ? null : new CodeExpression($"{target.Text}.Cast<object>().ElementAt({position})", ObjectType);
    }

    /// <summary>
    ///     Creates the expression that returns an object with its own type.
    /// </summary>
    /// <param name="inspectedObject">The object that the expression returns.</param>
    /// <returns>The expression with a cast if the compiler knows another type, or <see langword="null" /> if the types are incompatible.</returns>
    /// <remarks>RevitLookup replaces the ID of a built-in category with the <c>Category</c>.</remarks>
    public CodeExpression? CreateObject(InspectedObject inspectedObject)
    {
        if (inspectedObject.Type == Type || inspectedObject.Type is ReflectedType)
        {
            return this;
        }

        if (Type is ElementIdType)
        {
            return inspectedObject.Type is CategoryType ? new CodeExpression($"Category.GetCategory(doc, {Text})", CategoryType) : null;
        }

        return IsCompatible(inspectedObject) ? Cast(inspectedObject.Type) : null;
    }

    // An element of a linked document has the ID of the link before its own ID, for example 731204.GetLinkDocument().850211
    private static CodeExpression? CreateElement(string path, string revitVersion)
    {
        if (!ValuePath.TryParse(path, out var valuePath))
        {
            return null;
        }

        var expression = new CodeExpression("doc", DocumentType);
        foreach (var step in valuePath.Steps.Prepend(valuePath.Start))
        {
            switch (expression.Type)
            {
                case DocumentType when long.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out var elementId):
                    expression = new CodeExpression($"{expression.Text}.GetElement(new ElementId({FormatId(elementId, revitVersion)}))", ElementType);
                    break;
                case ElementType when step is ValuePath.LinkedDocumentStep:
                    expression = new CodeExpression($"((RevitLinkInstance){expression.Text}).{step}()", DocumentType);
                    break;
                default:
                    return null;
            }
        }

        return expression;
    }

    private static string FormatParameter(InspectedMember parameter)
    {
        return parameter switch
        {
            { BuiltInParameter: { } identifier } => $"get_Parameter(BuiltInParameter.{identifier})",
            { Guid: { } guid } => $"get_Parameter(new System.Guid(\"{guid}\"))",
            _ => $"LookupParameter({FormatText(parameter.Name)})"
        };
    }

    private CodeExpression? Convert(InspectedObject inspectedObject, string requiredType)
    {
        if (Type == requiredType || inspectedObject.Type is ReflectedType)
        {
            return this;
        }

        IReadOnlyList<string> types = [inspectedObject.Type, ..inspectedObject.BaseTypes];
        var knownRank = IndexOf(types, Type);

        return knownRank >= 0 && IndexOf(types, requiredType) >= knownRank ? this : CreateObject(inspectedObject);
    }

    private CodeExpression Cast(string type)
    {
        return new CodeExpression($"(({TypeName.FormatCode(type)}){Text})", type);
    }

    // The base classes of an object contain no interfaces. The name of an interface starts with I
    private bool IsCompatible(InspectedObject inspectedObject)
    {
        return Type is ObjectType || inspectedObject.BaseTypes.Contains(Type) || Type == $"System.Nullable`1[{inspectedObject.Type}]" || TypeName.Shorten(Type) is ['I', >= 'A' and <= 'Z', ..];
    }

    private static int IndexOf(IReadOnlyList<string> types, string type)
    {
        return types.Index().Where(item => item.Item == type).Select(item => item.Index).FirstOrDefault(-1);
    }

    private static string? FindKey(string path, string collection)
    {
        return path.StartsWith($"{collection}[\"", StringComparison.Ordinal) && path.IndexOf("\"]", StringComparison.Ordinal) == path.Length - 2 ? path[(collection.Length + 2)..^2] : null;
    }

    // In Revit 2024 and 2025, the constructor for Int32 is obsolete, and the compiler prefers it for a number without a suffix
    private static string FormatId(long elementId, string revitVersion)
    {
        return $"{elementId.ToString(CultureInfo.InvariantCulture)}{(revitVersion is "2024" or "2025" ? "L" : string.Empty)}";
    }

    private static string FormatText(string text)
    {
        return $"\"{string.Concat(text.Select(character => character switch
        {
            '"' or '\\' => $"\\{character}",
            _ when char.IsControl(character) => string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}"),
            _ => character.ToString()
        }))}\"";
    }
}
