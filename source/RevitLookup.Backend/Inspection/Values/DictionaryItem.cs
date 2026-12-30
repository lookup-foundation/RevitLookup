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

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Represents an item of a dictionary.
/// </summary>
/// <param name="Key">The key.</param>
/// <param name="Value">The value for the key.</param>
internal sealed record DictionaryItem(object? Key, object? Value)
{
    /// <summary>
    ///     Reads the key and the value of an object that the enumeration of a dictionary returned.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <returns>The item, or <see langword="null" /> if the object is neither a <see cref="KeyValuePair{TKey, TValue}" /> nor a <see cref="DictionaryEntry" />.</returns>
    public static DictionaryItem? Create(object item)
    {
        if (item is DictionaryEntry entry)
        {
            return new DictionaryItem(entry.Key, entry.Value);
        }

        var type = item.GetType();

        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>)
            ? new DictionaryItem(type.GetProperty(nameof(KeyValuePair<,>.Key))!.GetValue(item), type.GetProperty(nameof(KeyValuePair<,>.Value))!.GetValue(item))
            : null;
    }
}
