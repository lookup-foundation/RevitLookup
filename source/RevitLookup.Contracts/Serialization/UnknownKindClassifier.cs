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
///     Selects the type of a contract by its kind.
/// </summary>
/// <typeparam name="TContract">The contract with several kinds.</typeparam>
/// <typeparam name="TUnknown">The type of an unknown kind.</typeparam>
public sealed class UnknownKindClassifier<TContract, TUnknown> : JsonTypeClassifierFactory<TContract> where TUnknown : TContract
{
    /// <inheritdoc />
    public override JsonTypeClassifier CreateJsonClassifier(JsonTypeClassifierContext context, JsonSerializerOptions options)
    {
        var propertyName = JsonEncodedText.Encode(context.TypeDiscriminatorPropertyName!);
        var kinds = context.DerivedTypes.Select(derivedType => (Name: JsonEncodedText.Encode((string)derivedType.TypeDiscriminator!), Type: derivedType.DerivedType)).ToArray();

        return Classify;

        Type Classify(ref Utf8JsonReader reader)
        {
            while (reader.Read() && reader.TokenType is JsonTokenType.PropertyName)
            {
                var isKind = reader.ValueTextEquals(propertyName.EncodedUtf8Bytes);
                reader.Read();

                if (isKind)
                {
                    return FindType(ref reader);
                }

                reader.Skip();
            }

            return typeof(TUnknown);
        }

        Type FindType(ref Utf8JsonReader reader)
        {
            if (reader.TokenType is not JsonTokenType.String)
            {
                return typeof(TUnknown);
            }

            foreach (var kind in kinds)
            {
                if (reader.ValueTextEquals(kind.Name.EncodedUtf8Bytes))
                {
                    return kind.Type;
                }
            }

            return typeof(TUnknown);
        }
    }
}
