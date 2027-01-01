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
using RevitLookup.Contracts.Modules;
#if NET
using System.Runtime.Loader;
#endif

namespace RevitLookup.Backend.Modules;

/// <summary>
///     Contains extension members for <see cref="Assembly" />.
/// </summary>
internal static class AssemblyExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Assembly" />.
    /// </summary>
    /// <param name="assembly">A loaded assembly.</param>
    extension(Assembly assembly)
    {
        /// <summary>
        ///     Converts the assembly to the contract.
        /// </summary>
        /// <returns>The description of the assembly.</returns>
        public LoadedModule ToContract()
        {
            var name = assembly.GetName();

            return new LoadedModule
            {
                Name = name.Name ?? string.Empty,
                Version = name.Version?.ToString() ?? string.Empty,
                FullName = name.FullName,
                LoadContext = assembly.GetLoadContextName(),
                Path = assembly.IsDynamic || assembly.Location.Length == 0 ? null : assembly.Location
            };
        }

        private string GetLoadContextName()
        {
#if NET
            var loadContext = AssemblyLoadContext.GetLoadContext(assembly);

            return loadContext?.Name ?? loadContext?.ToString().TrimStart('"', ' ') ?? string.Empty;
#else
            return AppDomain.CurrentDomain.FriendlyName;
#endif
        }
    }
}
