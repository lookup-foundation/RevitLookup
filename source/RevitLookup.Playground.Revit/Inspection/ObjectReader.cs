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
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Opens the objects of the sample and reads their members.
/// </summary>
/// <param name="session">The session with the objects that open by their keys.</param>
/// <param name="objects">The open objects.</param>
/// <param name="members">The members of the classes.</param>
/// <param name="defaultValues">The values of the members that the sample doesn't specify.</param>
internal sealed class ObjectReader(SampleSession session, OpenObjects objects, ObjectMembers members, DefaultValues defaultValues)
{
    /// <summary>
    ///     The identifier of the action that selects geometry.
    /// </summary>
    public const string SelectActionId = "select";

    /// <summary>
    ///     The identifier of the action that moves the active view to geometry.
    /// </summary>
    public const string ShowActionId = "show";

    private static readonly ObjectAction[] GeometryActions =
    [
        new() { Id = SelectActionId, Name = "Select in Revit", Shortcut = "F6", CanExecute = true, ChangesModel = false },
        new() { Id = ShowActionId, Name = "Show in Revit", Shortcut = "F7", CanExecute = true, ChangesModel = false }
    ];

    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    /// <param name="path">The path. The path of an object in a linked document starts in the linked document or with the ID of the link.</param>
    /// <param name="document">The document with the elements, or <see langword="null" /> if no document is open.</param>
    /// <returns>The open object.</returns>
    /// <exception cref="ContractException">A part of the path has no object.</exception>
    public OpenObject Open(string path, SampleDocument? document)
    {
        if (document?.Link is not null && path.StartsWith(document.Key!, StringComparison.Ordinal))
        {
            document = document.Host;
        }

        if (!ObjectPath.TryParse(path, out var objectPath))
        {
            throw NotFound(path);
        }

        // The key of a ribbon panel contains the key of its tab, therefore the longest key is the right one
        for (var partCount = objectPath.Parts.Length; partCount > 0; partCount--)
        {
            if (FindRoot(objectPath.GetStart(partCount), document) is { } root)
            {
                return Follow(objects.Open(root), objectPath.Parts.Skip(partCount));
            }
        }

        throw NotFound(objectPath.Parts[0].Text);
    }

    /// <summary>
    ///     Describes an open object.
    /// </summary>
    /// <param name="openObject">The object.</param>
    /// <param name="units">The units of the quantity.</param>
    /// <returns>The description for the clients.</returns>
    public InspectedObject Describe(OpenObject openObject, UnitSystem units = UnitSystem.Project)
    {
        var quantity = ConvertQuantity(openObject.Item, openObject.Document, units);

        return new InspectedObject
        {
            ObjectId = openObject.Id,
            Path = openObject.Path,
            Name = openObject.Item.Title,
            Description = JoinTexts(openObject.Item.Description, quantity?.Text),
            Quantity = quantity,
            Summary = openObject.Item.Summary,
            Type = openObject.Item.Type,
            BaseTypes = members.GetBaseTypes(openObject.Item.Type),
            Element = openObject.Item is SampleElement element ? new ElementReference { DocumentId = element.Document.Id, ElementId = element.Id } : null,
            ItemCount = GetItemCount(openObject.Item),
            PreviewKind = openObject.Item.PreviewKind,
            Actions = CanSelectGeometry(openObject) ? [..openObject.Item.Actions, ..GeometryActions] : openObject.Item.Actions
        };
    }

    /// <summary>
    ///     Determines whether the emulated Revit can select an object that isn't an element.
    /// </summary>
    /// <param name="openObject">The object.</param>
    /// <returns><see langword="true" /> if the object is a face, an edge, a curve, or a solid of an element and the version of Revit can select it; otherwise, <see langword="false" />.</returns>
    public bool CanSelectGeometry(OpenObject openObject)
    {
        return openObject is { Element: not null, Item.Shape.Kind: ShapeKind.Curve or ShapeKind.CurveLoop or ShapeKind.Face or ShapeKind.Solid, Item: not SampleElement }
               && EmulatedSession.GetCapabilities(session.RevitVersion).Contains(RevitCapability.GeometrySelection);
    }

    /// <summary>
    ///     Determines whether an object is an instance of a class or of a class that derives from it.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <param name="typeName">The name of the class with or without its namespace.</param>
    /// <returns><see langword="true" /> if the object is an instance; otherwise, <see langword="false" />.</returns>
    public bool IsInstance(SampleObject item, string typeName)
    {
        return members.GetBaseTypes(item.Type).Prepend(item.Type).Any(type => type.EndsWith(typeName, StringComparison.OrdinalIgnoreCase) && (type.Length == typeName.Length || type[^(typeName.Length + 1)] == '.'));
    }

    /// <summary>
    ///     Finds the member at a path.
    /// </summary>
    /// <param name="openObject">The object at the start of the path.</param>
    /// <param name="path">The path from the object to the member.</param>
    /// <returns>The member and the object that has it.</returns>
    /// <exception cref="ContractException">A part of the path has no member.</exception>
    public (OpenObject Owner, ObjectMember Member) Find(OpenObject openObject, string path)
    {
        if (!ObjectPath.TryParse(path, out var objectPath))
        {
            throw NotFound(path);
        }

        if (objectPath.Parts is [.. var ownerParts, { Name: "Parameters", IsIndex: false }, { IsIndex: true, Index: null } parameterPart])
        {
            var parameterOwner = Follow(openObject, ownerParts);
            var parameter = SampleParameter.Find(ObjectMembers.GetParameters(parameterOwner.Item), parameterPart.Name) ?? throw NotFound(parameterPart.Text);

            return (parameterOwner, members.GetMembers(parameterOwner.Item).First(member => member.Parameter == parameter));
        }

        var owner = Follow(openObject, objectPath.Parts.SkipLast(1));
        var part = objectPath.Parts[^1];

        return (owner, part.IsIndex ? throw NotFound(part.Text) : FindMember(owner.Item, part.Name));
    }

    /// <summary>
    ///     Reads the member at a path.
    /// </summary>
    /// <param name="openObject">The object at the start of the path.</param>
    /// <param name="path">The path from the object to the member.</param>
    /// <param name="format">The limits and the units of the value.</param>
    /// <returns>The member. If a part of the path has no member, the state of the result is <see cref="MemberState.Failed" />, and its name is the path.</returns>
    public InspectedMember Read(OpenObject openObject, string path, ValueFormat format)
    {
        return Resolve(openObject, path, () =>
        {
            if (ObjectPath.TryParse(path, out var objectPath) && objectPath.Parts is [.., var itemPart] && (itemPart.Index is not null || itemPart.ElementId is not null))
            {
                return CreateResult(Follow(openObject, objectPath.Parts), itemPart, format.Units);
            }

            var (owner, member) = Find(openObject, path);

            return Read(owner, member, format);
        });
    }

    /// <summary>
    ///     Reads the member at a path without its value.
    /// </summary>
    /// <param name="openObject">The object at the start of the path.</param>
    /// <param name="path">The path from the object to the member.</param>
    /// <returns>The member. If a part of the path has no member, the state of the result is <see cref="MemberState.Failed" />, and its name is the path.</returns>
    public InspectedMember ReadDeclaration(OpenObject openObject, string path)
    {
        return Resolve(openObject, path, () => Find(openObject, path).Member.Description);
    }

    /// <summary>
    ///     Reads a member.
    /// </summary>
    /// <param name="owner">The object with the member.</param>
    /// <param name="member">The member.</param>
    /// <param name="format">The limits and the units of the value.</param>
    /// <returns>The member. If the state requires a separate call, the member has no value.</returns>
    public InspectedMember Read(OpenObject owner, ObjectMember member, ValueFormat format)
    {
        return member.State is MemberState.Pending ? CreateResult(owner, member, GetValue(owner, member), format) : member.Description;
    }

    /// <summary>
    ///     Creates the description of a called member.
    /// </summary>
    /// <param name="owner">The object with the member.</param>
    /// <param name="member">The member.</param>
    /// <param name="value">The result of the call.</param>
    /// <param name="format">The limits and the units of the value.</param>
    /// <returns>The member with its value or its exception.</returns>
    public InspectedMember CreateResult(OpenObject owner, ObjectMember member, SampleValue value, ValueFormat format)
    {
        var cost = MemberCost.Get(member.Declaration.Name);
        var result = member.Description with { ComputationMilliseconds = cost.Milliseconds, AllocatedBytes = cost.AllocatedBytes };

        return value is SampleFailure failure
            ? result with { State = MemberState.Failed, Exception = new MemberException { Type = failure.Type, Message = failure.Message } }
            : result with { State = MemberState.Evaluated, Value = Convert(value, owner, member, format) };
    }

    /// <summary>
    ///     Finds a member by its name.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <param name="name">The name of the member.</param>
    /// <returns>The member that an empty filter selects, or another one. A member of a class before a parameter, a method without parameters, and a member of a derived class have priority.</returns>
    /// <exception cref="ContractException">The object has no such member.</exception>
    public ObjectMember FindMember(SampleObject item, string name)
    {
        var candidates = members.GetMembers(item).Where(member => member.Declaration.Name == name).ToArray();
        var types = candidates.Select(static member => member.DeclaringType).Distinct().ToArray();

        return candidates
            .OrderBy(static member => !member.Matches(new MemberFilter()))
            .ThenBy(static member => member.State is MemberState.ArgumentsRequired)
            .ThenBy(static member => member.Parameter is not null)
            .ThenByDescending(member => types.IndexOf(member.DeclaringType))
            .ThenBy(static member => member.Declaration.Parameters?.Count)
            .FirstOrDefault() ?? throw NotFound(name);
    }

    /// <summary>
    ///     Opens the items of a collection.
    /// </summary>
    /// <param name="collection">The open collection.</param>
    /// <returns>The items in the order of the collection.</returns>
    /// <exception cref="ContractException">The object isn't a collection.</exception>
    public IEnumerable<OpenObject> OpenItems(OpenObject collection)
    {
        return GetItems(collection).Select((item, index) => objects.Open(item, $"{collection.Path}[{index}]", collection));
    }

    private InspectedMember CreateResult(OpenObject item, PathPart part, UnitSystem units)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Extension,
            Name = part.Text,
            DeclaringType = "System.Object",
            ReturnType = item.Item.Type,
            CanWrite = false,
            State = MemberState.Evaluated,
            Value = CreateValue(item, units)
        };
    }

    private static InspectedMember Resolve(OpenObject openObject, string path, Func<InspectedMember> read)
    {
        try
        {
            return read();
        }
        catch (ContractException exception) when (exception.Error is NotFoundError)
        {
            return new InspectedMember
            {
                Kind = MemberKind.Property,
                Name = path,
                DeclaringType = openObject.Item.Type,
                ReturnType = "System.Object",
                CanWrite = false,
                State = MemberState.Failed,
                Exception = new MemberException { Type = "System.MissingMemberException", Message = exception.Message }
            };
        }
    }

    private SampleObject? FindRoot(string key, SampleDocument? document)
    {
        if (document is not null)
        {
            if (key == SampleDocument.RootKey)
            {
                return document;
            }

            if (long.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                return document.FindElement(id);
            }
        }

        return session.Roots.FirstOrDefault(root => root.Key == key) ?? session.Identifiers.Find(key, document);
    }

    private OpenObject Follow(OpenObject start, IEnumerable<PathPart> parts)
    {
        var current = start;
        foreach (var part in parts)
        {
            current = part.IsIndex ? SelectItem(current, part) : OpenMember(current, part);
        }

        return current;
    }

    private OpenObject OpenMember(OpenObject owner, PathPart part)
    {
        if (owner.Item is SampleDocument document && part.ElementId is { } elementId)
        {
            return objects.Open(document.FindElement(elementId) ?? throw NotFound(part.Text));
        }

        var member = FindMember(owner.Item, part.Name);
        if (member.State is not MemberState.Pending)
        {
            throw NotFound(part.Text);
        }

        return GetValue(owner, member) switch
        {
            SampleObject item => objects.Open(item, GetPath(owner, member), owner),
            SampleCollection collection => OpenCollection(owner, member, collection),
            InspectedValue and ColorValue color => objects.Open(new SampleColor(color), GetPath(owner, member), owner),
            VectorValue vector => objects.Open(SampleGeometry.CreatePointObject(vector.Text, vector), GetPath(owner, member), owner),
            InspectedValue and ForgeTypeIdValue typeId => objects.Open(CreateTypeId(typeId), GetPath(owner, member), owner),
            _ => throw NotFound(part.Text)
        };
    }

    private OpenObject SelectItem(OpenObject collection, PathPart part)
    {
        var items = GetItems(collection);
        var item = part.Index is { } index ? items.ElementAtOrDefault(index) : SampleParameter.Find(items.OfType<SampleParameter>(), part.Name) ?? items.FirstOrDefault(item => item.Name == part.Name);

        return objects.Open(item ?? throw NotFound(part.Text), $"{collection.Path}{part.Text}", collection);
    }

    private static int? GetItemCount(SampleObject item)
    {
        return item switch
        {
            OpenCollection { Items.Count: var itemCount } => itemCount,
            _ when item.FindValue(nameof(IEnumerable.GetEnumerator)) is SampleCollection { ItemCount: var itemCount } => itemCount,
            _ => null
        };
    }

    private static IReadOnlyList<SampleObject> GetItems(OpenObject collection)
    {
        return collection.Item switch
        {
            OpenCollection { Items: var items } => items,
            var item when item.FindValue(nameof(IEnumerable.GetEnumerator)) is SampleCollection items => [.. items.GetItems()],
            _ => throw NotFound(collection.Path)
        };
    }

    private SampleValue GetValue(OpenObject owner, ObjectMember member)
    {
        return member.Parameter?.Value ?? owner.Item.FindValue(member.Declaration.Name) ?? defaultValues.Create(owner.Item, member.Declaration);
    }

    private InspectedValue Convert(SampleValue value, OpenObject owner, ObjectMember member, ValueFormat format)
    {
        return value switch
        {
            string text => text.Length > format.MaxTextLength ? new TextValue { Text = text[..format.MaxTextLength], Length = text.Length } : new TextValue { Text = text },
            bool flag => new BooleanValue { Value = flag, Text = flag ? "true" : "false" },
            double number => SampleValues.Number(number),
            SampleQuantity quantity => SelectUnits().Convert(quantity),
            VectorValue vector => vector with { Quantities = SelectUnits().Convert(vector) },
            InspectedValue result => result,
            SampleImage image => new ImageValue { ObjectId = objects.Open(image, GetPath(owner, member), owner).Id, WidthPixels = image.Width, HeightPixels = image.Height, Text = image.Name },
            SampleObject item => CreateValue(objects.Open(item, GetPath(owner, member), owner), format.Units),
            SampleCollection collection => CreateValue(collection, OpenCollection(owner, member, collection), format),
            SampleFailure failure => throw new InvalidOperationException(failure.Message)
        };

        ProjectUnits SelectUnits() => ProjectUnits.Select(format.Units, owner.Document ?? session.Document);
    }

    private ObjectValue CreateValue(OpenObject openObject, UnitSystem units)
    {
        var item = openObject.Item;
        var quantity = ConvertQuantity(item, openObject.Document, units);

        return new ObjectValue
        {
            ObjectId = openObject.Id,
            Text = JoinTexts(item.Key is null ? JoinTexts(item.Text, item.Description) : item.Text, quantity?.Text),
            Identity = item.Identity,
            Quantity = quantity
        };
    }

    private CollectionValue CreateValue(SampleCollection collection, OpenObject openCollection, ValueFormat format)
    {
        var items = collection.GetItems().Take(format.MaxItemCount).ToArray();
        var quantities = Array.ConvertAll(items, item => ConvertQuantity(item, openCollection.Document, format.Units));

        return new CollectionValue
        {
            ObjectId = openCollection.Id,
            ItemCount = collection.ItemCount,
            FirstItems = [.. items.Zip(quantities, static (item, quantity) => JoinTexts(item.Text, quantity?.Text))],
            FirstQuantities = Array.Exists(quantities, static quantity => quantity is not null) ? quantities : null,
            Text = collection.Text
        };
    }

    private QuantityValue? ConvertQuantity(SampleObject item, SampleDocument? document, UnitSystem units)
    {
        return item.Quantity is { } quantity ? ProjectUnits.Select(units, document ?? session.Document).Convert(quantity) : null;
    }

    [return: NotNullIfNotNull(nameof(text))]
    private static string? JoinTexts(string? text, string? nextText)
    {
        return text is null || nextText is null ? text ?? nextText : $"{text}, {nextText}";
    }

    private OpenObject OpenCollection(OpenObject owner, ObjectMember member, SampleCollection collection)
    {
        return objects.Open(new OpenCollection(member.Declaration.ReturnType!, collection), GetPath(owner, member), owner);
    }

    private static SampleObject CreateTypeId(ForgeTypeIdValue typeId)
    {
        return new SampleObject("Autodesk.Revit.DB.ForgeTypeId", typeId.Text)
        {
            Description = typeId.Id,
            Values = memberName => memberName switch
            {
                "TypeId" => typeId.Id,
                _ => default(SampleValue?)
            }
        };
    }

    private static string GetPath(OpenObject owner, ObjectMember member)
    {
        // The path of a collection already contains the member that returned the parameters
        if (owner.Item is OpenCollection && member.Parameter is not null)
        {
            var parameterPath = InspectionPath.CreateMemberPath(member.Description);

            return $"{owner.Path}{parameterPath[parameterPath.IndexOf('[')..]}";
        }

        return member.Declaration.Kind is MemberKind.Method or MemberKind.Extension
            ? $"{owner.Path}.{member.Declaration.Name}()"
            : $"{owner.Path}.{InspectionPath.CreateMemberPath(member.Description)}";
    }

    private static ContractException NotFound(string missingPart)
    {
        return new ContractException(new NotFoundError { MissingPart = missingPart });
    }
}
