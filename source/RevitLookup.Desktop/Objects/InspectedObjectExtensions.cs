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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Objects;

/// <summary>
///     Contains extension members for <see cref="InspectedObject" /> to compare and copy objects, to select them in Revit, and to delete them.
/// </summary>
internal static class InspectedObjectExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="InspectedObject" />.
    /// </summary>
    /// <param name="inspectedObject">The object.</param>
    extension(InspectedObject inspectedObject)
    {
        /// <summary>
        ///     Gets the value that is equal for the same object of Revit in two responses.
        /// </summary>
        /// <remarks>Each response can contain another <see cref="InspectedObject.ObjectId" /> for the same object.</remarks>
        public object Identity => (object?)inspectedObject.Element ?? inspectedObject.Path;

        /// <summary>
        ///     Gets the quantity that describes the object, for example the area of a face, or <see langword="null" /> if the object has none.
        /// </summary>
        public QuantityValue? Quantity => (inspectedObject.Value as ObjectValue)?.Quantity;

        /// <summary>
        ///     Gets the name and the quantity with all significant digits.
        /// </summary>
        /// <remarks>The faces of a solid have one name, and only the quantity identifies a face in a copied list.</remarks>
        public string CompleteName => inspectedObject.Quantity is { } quantity ? $"{inspectedObject.Name}, {quantity.CompleteText}" : inspectedObject.Name;

        /// <summary>
        ///     Gets a value indicating whether Revit can select the object and move the active view to it.
        /// </summary>
        /// <remarks>Revit 2023 and later can select a part of the geometry of an element.</remarks>
        public bool IsSelectable => inspectedObject.Element is not null || inspectedObject.Actions.Any(static action => action is { Shortcut: "F6", CanExecute: true });

        /// <summary>
        ///     Gets a value indicating whether Revit can delete the element.
        /// </summary>
        /// <remarks>Several described objects have no commands. Revit checks these elements during the deletion.</remarks>
        public bool IsDeletable => inspectedObject.Element is not null && inspectedObject.Actions.All(static action => action is not { Shortcut: "Delete", CanExecute: false });
    }

    /// <summary>
    ///     Defines extensions for a set of <see cref="InspectedObject" />.
    /// </summary>
    /// <param name="objects">The objects.</param>
    extension(IEnumerable<InspectedObject> objects)
    {
        /// <summary>
        ///     Determines whether two sets contain the same objects of Revit in any order.
        /// </summary>
        /// <param name="otherObjects">The other set.</param>
        /// <returns><see langword="true" /> if the sets contain the same objects; otherwise, <see langword="false" />.</returns>
        public bool HasSameObjects(IEnumerable<InspectedObject> otherObjects)
        {
            return objects.Select(inspectedObject => inspectedObject.Identity).ToHashSet().SetEquals(otherObjects.Select(inspectedObject => inspectedObject.Identity));
        }
    }
}
