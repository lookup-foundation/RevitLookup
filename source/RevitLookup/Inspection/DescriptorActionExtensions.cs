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

using Autodesk.Revit.DB;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Descriptors.Actions;

namespace RevitLookup.Inspection;

/// <summary>
///     Contains extension members for <see cref="DescriptorAction{TContext}" />.
/// </summary>
internal static class DescriptorActionExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="DescriptorAction{TContext}" />.
    /// </summary>
    /// <param name="action">The command of an object.</param>
    extension(DescriptorAction<Document> action)
    {
        /// <summary>
        ///     Converts the command to the contract and checks its condition.
        /// </summary>
        /// <param name="value">The object that has the command.</param>
        /// <param name="document">The document of the object, or <see langword="null" /> if no document is open.</param>
        public ObjectAction ToContract(object value, Document? document)
        {
            return new ObjectAction
            {
                Id = action.Id,
                Name = action.Name,
                Shortcut = action.Shortcut,
                CanExecute = action.CanExecute(value, document),
                ChangesModel = action.ChangesModel
            };
        }
    }
}
