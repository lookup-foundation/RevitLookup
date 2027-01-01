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

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Specifies how the window shows a set of objects.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<ComparisonLayout>))]
internal enum ComparisonLayout
{
    /// <summary>
    ///     A layout of a later version of RevitLookup, in place of which the window shows <see cref="List" />.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     A row is a member with its common value or with its most frequent values.
    /// </summary>
    List,

    /// <summary>
    ///     A row is an object, and a column is a member.
    /// </summary>
    Table,

    /// <summary>
    ///     A card is the distribution of the values of one member.
    /// </summary>
    Charts
}
