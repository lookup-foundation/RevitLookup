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

using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace RevitLookup.Architecture.Tests.Descriptors;

/// <summary>
///     Reads the metadata of an assembly.
/// </summary>
/// <remarks>The assemblies of Revit contain native code for Windows, and .NET reads their metadata on every operating system.</remarks>
internal sealed class AssemblyMetadata : IDisposable
{
    private readonly PEReader _assembly;
    private readonly MetadataReader _reader;

    public AssemblyMetadata(string path)
    {
        _assembly = new PEReader(File.OpenRead(path));
        _reader = _assembly.GetMetadataReader();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _assembly.Dispose();
    }

    /// <summary>
    ///     Reads the names of the assemblies that the code of the assembly uses.
    /// </summary>
    public string[] ReadReferences()
    {
        return _reader.AssemblyReferences.Select(handle => _reader.GetString(_reader.GetAssemblyReference(handle).Name)).ToArray();
    }

    /// <summary>
    ///     Reads the full names of the types that the assembly adds to a descriptor map.
    /// </summary>
    /// <remarks>Each call of the generic method <c>DescriptorMapBuilder.Add</c> with a different type has a record in the metadata.</remarks>
    public string[] ReadDescribedTypes()
    {
        return Enumerable.Range(1, _reader.GetTableRowCount(TableIndex.MethodSpec))
            .Select(row => _reader.GetMethodSpecification(MetadataTokens.MethodSpecificationHandle(row)))
            .Where(IsRegistration)
            .Select(ReadTypeArgument)
            .ToArray();
    }

    /// <summary>
    ///     Reads the types that the assembly defines.
    /// </summary>
    /// <returns>The full name of the base type for the full name of each type.</returns>
    public Dictionary<string, string> ReadBaseTypes()
    {
        return _reader.TypeDefinitions
            .Select(_reader.GetTypeDefinition)
            .Where(static type => !type.IsNested && !type.BaseType.IsNil && type.BaseType.Kind != HandleKind.TypeSpecification)
            .ToDictionary(type => $"{_reader.GetString(type.Namespace)}.{_reader.GetString(type.Name)}", type => GetFullName(type.BaseType));
    }

    private bool IsRegistration(MethodSpecification specification)
    {
        if (specification.Method.Kind != HandleKind.MemberReference)
        {
            return false;
        }

        var method = _reader.GetMemberReference((MemberReferenceHandle)specification.Method);
        return _reader.GetString(method.Name) == "Add" && method.Parent.Kind == HandleKind.TypeReference && GetFullName(method.Parent).EndsWith(".DescriptorMapBuilder", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Reads the type argument of a generic method with one type parameter.
    /// </summary>
    /// <remarks>The specification <see href="https://ecma-international.org/publications-and-standards/standards/ecma-335/">ECMA-335</see> describes the signature in the section II.23.2.15.</remarks>
    private string ReadTypeArgument(MethodSpecification specification)
    {
        var signature = _reader.GetBlobReader(specification.Signature);
        signature.ReadSignatureHeader();
        signature.ReadCompressedInteger();
        signature.ReadSignatureTypeCode();

        return GetFullName(signature.ReadTypeHandle());
    }

    private string GetFullName(EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeReference)
        {
            var reference = _reader.GetTypeReference((TypeReferenceHandle)handle);
            return $"{_reader.GetString(reference.Namespace)}.{_reader.GetString(reference.Name)}";
        }

        var definition = _reader.GetTypeDefinition((TypeDefinitionHandle)handle);
        return $"{_reader.GetString(definition.Namespace)}.{_reader.GetString(definition.Name)}";
    }
}
