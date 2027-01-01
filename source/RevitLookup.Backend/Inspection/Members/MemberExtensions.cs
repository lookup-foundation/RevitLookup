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
using LookupEngine.Abstractions;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;
using MemberState = LookupEngine.Abstractions.Enums.MemberState;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Provides extension methods for the members of a type.
/// </summary>
internal static class MemberExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="DecomposedMember" />.
    /// </summary>
    /// <param name="member">The member.</param>
    extension(DecomposedMember member)
    {
        /// <summary>
        ///     Gets the name of the member without the types of its parameters.
        /// </summary>
        public string PlainName => member.MemberInfo?.Name ?? member.Name;

        /// <summary>
        ///     Gets the step that adds the member to a path, for example <c>.GetLayers()</c>.
        /// </summary>
        public string PathStep => member.MemberInfo is MethodInfo ? $".{member.PlainName}()" : $".{member.PlainName}";

        /// <summary>
        ///     Gets a value indicating whether only <see cref="MemberFilter.IncludeRootMembers" /> selects the member.
        /// </summary>
        public bool IsRoot => member.MemberInfo?.DeclaringType == typeof(object);

        /// <summary>
        ///     Gets a value indicating whether the member is a generic method, which only a C# script can call.
        /// </summary>
        public bool IsGeneric => member.MemberInfo is MethodInfo { IsGenericMethodDefinition: true };

        /// <summary>
        ///     Gets a value indicating whether only <see cref="MemberFilter.IncludeUnsupported" /> selects the member.
        /// </summary>
        /// <remarks>
        ///     LookupEngine recognizes a generic method as unsupported only if the method has parameters.
        ///     If the descriptor of the declaring type failed, the value of a disabled member is the exception, and each filter selects the member.
        /// </remarks>
        public bool IsUnsupported => member is { State: MemberState.Unsupported } or { State: MemberState.Disabled, Value.RawValue: null } || member.IsGeneric && member.MemberInfo!.GetMemberParameters().Length == 0;
    }

    /// <summary>
    ///     Defines extensions for <see cref="MethodInfo" />.
    /// </summary>
    /// <param name="method">The method.</param>
    extension(MethodInfo method)
    {
        /// <summary>
        ///     Checks whether a request for values calls the method without parameters.
        /// </summary>
        /// <param name="declaringType">The type that declares the method.</param>
        /// <returns><see langword="true" /> for a method of .NET and of the Revit API that returns a value; otherwise, <see langword="false" />.</returns>
        public bool IsRead(Type declaringType)
        {
            if (method.ReturnType == typeof(void))
            {
                return false;
            }

            return declaringType.Namespace switch
            {
                null => true,
                { } name when IsWithin(name, "System.Windows") => false,
                { } name => IsWithin(name, "System") || IsWithin(name, "Autodesk.Revit")
            };
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="MemberInfo" />.
    /// </summary>
    /// <param name="member">The member.</param>
    extension(MemberInfo member)
    {
        /// <summary>
        ///     Returns the parameters of a method or an indexer.
        /// </summary>
        /// <returns>The parameters, or an empty array for another member.</returns>
        public ParameterInfo[] GetMemberParameters()
        {
            return member switch
            {
                MethodInfo method => method.GetParameters(),
                PropertyInfo property => property.GetIndexParameters(),
                _ => []
            };
        }

        /// <summary>
        ///     Returns the declared type of the value of the member.
        /// </summary>
        /// <returns>The type of a property, a field, or an event handler, or the type that a method returns.</returns>
        public Type GetValueType()
        {
            return member switch
            {
                PropertyInfo property => property.PropertyType,
                MethodInfo method => method.ReturnType,
                FieldInfo field => field.FieldType,
                EventInfo { EventHandlerType: { } handlerType } => handlerType,
                _ => typeof(object)
            };
        }
    }

    private static bool IsWithin(string name, string parentName)
    {
        return name == parentName || name.StartsWith($"{parentName}.", StringComparison.Ordinal);
    }
}
