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

using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitLookup.Contracts.Serialization;

/// <summary>
///     Converts a member of an enumeration to its name in camel case and back.
/// </summary>
/// <typeparam name="TEnum">The enumeration with the member <c>UnknownFutureValue</c>.</typeparam>
/// <remarks>An unknown name becomes <c>UnknownFutureValue</c>.</remarks>
internal sealed class UnknownFutureValueEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
{
    private static readonly TEnum UnknownFutureValue = Enum.Parse<TEnum>("UnknownFutureValue");

    private static readonly (JsonEncodedText Name, TEnum Value)[] Members = Enum.GetValues<TEnum>()
        .Select(value => (JsonEncodedText.Encode(JsonNamingPolicy.CamelCase.ConvertName(value.ToString())), value))
        .ToArray();

    /// <inheritdoc />
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.String)
        {
            throw new JsonException($"The value of {typeof(TEnum).Name} must be the name of a member.");
        }

        foreach (var member in Members)
        {
            if (reader.ValueTextEquals(member.Name.EncodedUtf8Bytes))
            {
                return member.Value;
            }
        }

        return UnknownFutureValue;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        foreach (var member in Members)
        {
            if (EqualityComparer<TEnum>.Default.Equals(member.Value, value))
            {
                writer.WriteStringValue(member.Name);
                return;
            }
        }

        throw new JsonException($"The number {value:D} is not a member of {typeof(TEnum).Name}.");
    }
}
