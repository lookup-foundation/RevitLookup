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

using System.Reflection;
using System.Reflection.Emit;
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
            .Where(specification => IsRegistration(specification, "DescriptorMapBuilder"))
            .Select(ReadTypeArgument)
            .ToArray();
    }

    /// <summary>
    ///     Reads the commands that the assembly adds to an action map, in the order of their registration.
    /// </summary>
    /// <remarks>The initializer of a set creates each command and passes it to the generic method <c>ActionMapBuilder.Add</c>.</remarks>
    public List<RegisteredAction> ReadActions()
    {
        var actions = new List<RegisteredAction>();
        var initializers = _reader.TypeDefinitions
            .Select(handle => FindMethod(_reader.GetTypeDefinition(handle), ".cctor"))
            .OfType<MethodDefinition>();

        foreach (var initializer in initializers)
        {
            string? actionId = null;
            foreach (var instruction in ReadInstructions(initializer))
            {
                if (instruction.OpCode == OpCodes.Newobj)
                {
                    actionId = FindActionId(MetadataTokens.EntityHandle(instruction.Token)) ?? actionId;
                }

                if (instruction.OpCode.OperandType == OperandType.InlineMethod && MetadataTokens.EntityHandle(instruction.Token) is { Kind: HandleKind.MethodSpecification } method)
                {
                    var specification = _reader.GetMethodSpecification((MethodSpecificationHandle)method);
                    if (IsRegistration(specification, "ActionMapBuilder`1"))
                    {
                        actions.Add(new RegisteredAction(ReadTypeArgument(specification), actionId!));
                    }
                }
            }
        }

        return actions;
    }

    /// <summary>
    ///     Reads the names of the classes that implement an interface of the assembly.
    /// </summary>
    /// <param name="interfaceName">The name of the interface without the namespace.</param>
    /// <remarks>A class that derives from an implementation isn't in the list.</remarks>
    public string[] ReadImplementations(string interfaceName)
    {
        return _reader.TypeDefinitions
            .Select(_reader.GetTypeDefinition)
            .Where(type => type.GetInterfaceImplementations().Select(handle => _reader.GetInterfaceImplementation(handle).Interface).Any(IsInterface))
            .Select(type => _reader.GetString(type.Name))
            .ToArray();

        bool IsInterface(EntityHandle handle)
        {
            return handle.Kind == HandleKind.TypeDefinition && _reader.GetString(_reader.GetTypeDefinition((TypeDefinitionHandle)handle).Name) == interfaceName;
        }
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

    /// <summary>
    ///     Reads the names and the numbers of an enumeration.
    /// </summary>
    /// <param name="fullName">The full name of the enumeration.</param>
    public Dictionary<string, long> ReadEnumeration(string fullName)
    {
        return _reader.GetTypeDefinition(_reader.TypeDefinitions.Single(handle => GetFullName(handle) == fullName))
            .GetFields()
            .Select(_reader.GetFieldDefinition)
            .Where(static field => field.Attributes.HasFlag(FieldAttributes.Literal))
            .ToDictionary(field => _reader.GetString(field.Name), field => ReadNumber(_reader.GetConstant(field.GetDefaultValue())));
    }

    /// <summary>
    ///     Reads the public static properties of the public types that return a type.
    /// </summary>
    /// <param name="returnType">The full name of the type.</param>
    /// <returns>The names of the properties after the names of their classes, for example <c>SpecTypeId.Boolean.YesNo</c>.</returns>
    public string[] ReadStaticProperties(string returnType)
    {
        return _reader.TypeDefinitions
            .Where(IsPublic)
            .SelectMany(handle => _reader.GetTypeDefinition(handle)
                .GetProperties()
                .Select(_reader.GetPropertyDefinition)
                .Where(property => !property.GetAccessors().Getter.IsNil && IsStaticGetter(_reader.GetMethodDefinition(property.GetAccessors().Getter), returnType))
                .Select(property => $"{GetNestedName(handle)}.{_reader.GetString(property.Name)}"))
            .ToArray();
    }

    /// <summary>
    ///     Reads the public types with their public members.
    /// </summary>
    /// <returns>The full name of each type, and the names of its methods, accessors, and fields after this name.</returns>
    public string[] ReadPublicApi()
    {
        return _reader.TypeDefinitions
            .Where(IsPublic)
            .SelectMany(handle =>
            {
                var type = _reader.GetTypeDefinition(handle);
                var typeName = GetFullName(handle);
                var methods = type.GetMethods()
                    .Select(_reader.GetMethodDefinition)
                    .Where(static method => (method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public)
                    .Select(method => _reader.GetString(method.Name));

                var fields = type.GetFields()
                    .Select(_reader.GetFieldDefinition)
                    .Where(static field => (field.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public)
                    .Select(field => _reader.GetString(field.Name));

                return methods.Concat(fields).Select(name => $"{typeName}.{name}").Prepend(typeName);
            })
            .ToArray();
    }

    private bool IsPublic(TypeDefinitionHandle handle)
    {
        var type = _reader.GetTypeDefinition(handle);

        return (type.Attributes & TypeAttributes.VisibilityMask) switch
        {
            TypeAttributes.Public => true,
            TypeAttributes.NestedPublic => IsPublic(type.GetDeclaringType()),
            _ => false
        };
    }

    private bool IsStaticGetter(MethodDefinition method, string returnType)
    {
        if (!method.Attributes.HasFlag(MethodAttributes.Static) || (method.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public)
        {
            return false;
        }

        var signature = _reader.GetBlobReader(method.Signature);
        signature.ReadSignatureHeader();
        signature.ReadCompressedInteger();

        return signature.ReadSignatureTypeCode() == SignatureTypeCode.TypeHandle && GetFullName(signature.ReadTypeHandle()) == returnType;
    }

    private string GetNestedName(TypeDefinitionHandle handle)
    {
        var type = _reader.GetTypeDefinition(handle);
        var name = _reader.GetString(type.Name);

        return type.IsNested ? $"{GetNestedName(type.GetDeclaringType())}.{name}" : name;
    }

    private long ReadNumber(Constant constant)
    {
        return Convert.ToInt64(_reader.GetBlobReader(constant.Value).ReadConstant(constant.TypeCode));
    }

    private bool IsRegistration(MethodSpecification specification, string builderName)
    {
        if (specification.Method.Kind != HandleKind.MemberReference)
        {
            return false;
        }

        var method = _reader.GetMemberReference((MemberReferenceHandle)specification.Method);
        return _reader.GetString(method.Name) == "Add" && method.Parent.Kind is HandleKind.TypeReference or HandleKind.TypeSpecification && GetFullName(method.Parent).EndsWith($".{builderName}", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Finds the identifier of the command that a constructor creates.
    /// </summary>
    /// <returns>The text that the property <c>Id</c> returns, or <see langword="null" /> if the constructor belongs to another class.</returns>
    private string? FindActionId(EntityHandle constructor)
    {
        var type = constructor.Kind == HandleKind.MethodDefinition
            ? _reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType()
            : GetGenericDefinition(_reader.GetMemberReference((MemberReferenceHandle)constructor).Parent);

        if (type.Kind != HandleKind.TypeDefinition || FindMethod(_reader.GetTypeDefinition((TypeDefinitionHandle)type), "get_Id") is not { } property)
        {
            return null;
        }

        var text = ReadInstructions(property).Single(static instruction => instruction.OpCode == OpCodes.Ldstr);
        return _reader.GetUserString((UserStringHandle)MetadataTokens.Handle(text.Token));
    }

    private MethodDefinition? FindMethod(TypeDefinition type, string name)
    {
        foreach (var handle in type.GetMethods())
        {
            var method = _reader.GetMethodDefinition(handle);
            if (_reader.GetString(method.Name) == name)
            {
                return method;
            }
        }

        return null;
    }

    private List<MethodInstruction> ReadInstructions(MethodDefinition method)
    {
        return MethodInstruction.ReadAll(_assembly.GetMethodBody(method.RelativeVirtualAddress).GetILReader());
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

    /// <summary>
    ///     Returns the generic type of a constructed type, for example <c>List`1</c> of <c>List&lt;string&gt;</c>, or the type itself.
    /// </summary>
    private EntityHandle GetGenericDefinition(EntityHandle handle)
    {
        if (handle.Kind != HandleKind.TypeSpecification)
        {
            return handle;
        }

        var signature = _reader.GetBlobReader(_reader.GetTypeSpecification((TypeSpecificationHandle)handle).Signature);
        signature.ReadSignatureTypeCode();
        signature.ReadSignatureTypeCode();

        return signature.ReadTypeHandle();
    }

    private string GetFullName(EntityHandle handle)
    {
        handle = GetGenericDefinition(handle);
        if (handle.Kind == HandleKind.TypeReference)
        {
            var reference = _reader.GetTypeReference((TypeReferenceHandle)handle);
            return $"{_reader.GetString(reference.Namespace)}.{_reader.GetString(reference.Name)}";
        }

        var definition = _reader.GetTypeDefinition((TypeDefinitionHandle)handle);
        return $"{_reader.GetString(definition.Namespace)}.{_reader.GetString(definition.Name)}";
    }
}
