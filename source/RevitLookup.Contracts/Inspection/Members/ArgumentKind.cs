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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Inspection.Members;

/// <summary>
///     Determines the text that describes an argument of a method.
/// </summary>
/// <remarks>The text of the default value and <c>null</c> for a nullable type are valid for each kind other than <see cref="Unsupported" />.</remarks>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<ArgumentKind>))]
public enum ArgumentKind
{
    /// <summary>
    ///     A kind of a later minor version of the protocol.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     A string or one character.
    /// </summary>
    Text,

    /// <summary>
    ///     The text <c>true</c> or <c>false</c>.
    /// </summary>
    Boolean,

    /// <summary>
    ///     A number with a point before its fraction, for example <c>3.28</c>.
    /// </summary>
    Number,

    /// <summary>
    ///     A date with or without a time, for example <c>2027-01-31</c>.
    /// </summary>
    Date,

    /// <summary>
    ///     A GUID.
    /// </summary>
    Guid,

    /// <summary>
    ///     The name of a value from <see cref="MemberParameter.Options" />, or several names with commas between them for flags.
    /// </summary>
    Enum,

    /// <summary>
    ///     The ID of an element. A parameter whose type is a class of elements also accepts the unique ID.
    /// </summary>
    ElementId,

    /// <summary>
    ///     The ID of a category, for example <c>-2000011</c>.
    /// </summary>
    CategoryId,

    /// <summary>
    ///     The <see cref="Sessions.OpenDocument.Id" /> of an open document. An empty text selects the document of the object.
    /// </summary>
    Document,

    /// <summary>
    ///     The identifier of a <c>ForgeTypeId</c>, for example <c>autodesk.spec.aec:length-2.0.0</c>.
    /// </summary>
    ForgeTypeId,

    /// <summary>
    ///     Three coordinates with commas between them, for example <c>0, 0, 1</c>.
    /// </summary>
    Vector,

    /// <summary>
    ///     Two coordinates with a comma between them, for example <c>0.5, 0.5</c>.
    /// </summary>
    Uv,

    /// <summary>
    ///     Only a C# script can create the argument.
    /// </summary>
    Unsupported
}
