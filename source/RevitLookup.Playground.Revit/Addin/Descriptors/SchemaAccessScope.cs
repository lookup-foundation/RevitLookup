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

namespace RevitLookup.Descriptors.Storage;

/// <summary>
///     Represents a scope in which every schema is readable. The sample schemas have no check of the access.
/// </summary>
internal sealed class SchemaAccessScope : IDisposable
{
    /// <summary>
    ///     Opens a scope.
    /// </summary>
    /// <returns>A <see cref="SchemaAccessScope" />.</returns>
    public static SchemaAccessScope Open()
    {
        return new SchemaAccessScope();
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
