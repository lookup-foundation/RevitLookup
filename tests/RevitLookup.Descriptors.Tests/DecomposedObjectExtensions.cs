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

using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;

namespace RevitLookup.Descriptors.Tests;

/// <summary>
///     Contains extension members for <see cref="DecomposedObject" />.
/// </summary>
internal static class DecomposedObjectExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="DecomposedObject" />.
    /// </summary>
    /// <param name="decomposition">The object that contains the members.</param>
    extension(DecomposedObject decomposition)
    {
        /// <summary>
        ///     Returns the only member or extension with the specified name.
        /// </summary>
        /// <param name="name">The name without the types of the parameters.</param>
        public DecomposedMember GetMember(string name)
        {
            return decomposition.GetMembers(name).Single();
        }

        /// <summary>
        ///     Returns every overload of a member with the specified name.
        /// </summary>
        /// <param name="name">The name without the types of the parameters.</param>
        public DecomposedMember[] GetMembers(string name)
        {
            return decomposition.Members.Where(member => (member.MemberInfo?.Name ?? member.Name) == name).ToArray();
        }

        /// <summary>
        ///     Returns the variants of the only member or extension with the specified name.
        /// </summary>
        /// <param name="name">The name without the types of the parameters.</param>
        public IVariant[] GetVariants(string name)
        {
            return ((IEnumerable<IVariant>)decomposition.GetMember(name).Value.RawValue!).ToArray();
        }
    }
}
