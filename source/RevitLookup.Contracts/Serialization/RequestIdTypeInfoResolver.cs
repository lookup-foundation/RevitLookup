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
using System.Text.Json.Serialization.Metadata;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Serialization;

/// <summary>
///     Resolves the JSON metadata of the identifier that a cancellation of a request contains.
/// </summary>
/// <remarks>The formatter of StreamJsonRpc registers the converter of the identifier, which a source-generated context can't contain.</remarks>
internal sealed class RequestIdTypeInfoResolver : IJsonTypeInfoResolver
{
    /// <inheritdoc />
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        if (type != typeof(RequestId))
        {
            return null;
        }

        var converter = options.Converters.FirstOrDefault(candidate => candidate.CanConvert(type));

        return converter is null ? null : JsonMetadataServices.CreateValueInfo<RequestId>(options, converter);
    }
}
