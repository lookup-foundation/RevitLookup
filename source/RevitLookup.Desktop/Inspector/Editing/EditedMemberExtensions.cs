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

using System.Globalization;
using System.Text.RegularExpressions;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Desktop.Inspector.Editing;

/// <summary>
///     Contains extension members for <see cref="InspectedMember" /> to change its value as a text.
/// </summary>
internal static partial class EditedMemberExtensions
{
    private const string BooleanType = "System.Boolean";
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";
    private const string TextType = "System.String";

    private static readonly string[] BooleanOptions = ["true", "false"];

    /// <summary>
    ///     Defines extensions for <see cref="InspectedMember" />.
    /// </summary>
    /// <param name="member">The member with its value.</param>
    extension(InspectedMember member)
    {
        /// <summary>
        ///     Gets a value indicating whether a text describes the values that the member accepts.
        /// </summary>
        /// <remarks>Some properties accept only an object without a text, for example a <c>BoundingBoxXYZ</c>.</remarks>
        public bool HasEditedText => member is { CanWrite: true, State: MemberState.Evaluated }
                                     && (member.Kind is MemberKind.Parameter
                                         || member.ReturnType is TextType or ElementIdType
                                         || member.Value is BooleanValue or NumberValue or QuantityValue or VectorValue or EnumValue or TextValue or ForgeTypeIdValue
                                         || member.Value is ObjectValue value && FindElementId(value.Text) is not null);

        /// <summary>
        ///     Gets the names that a person selects in place of a text, or <see langword="null" />.
        /// </summary>
        public IReadOnlyList<string>? EditedOptions => member switch
        {
            { ReturnType: BooleanType } => BooleanOptions,
            // A combination of flags has no separate name
            { Options: { } options, Value: not EnumValue } => options,
            { Options: { } options, Value: EnumValue value } when options.Contains(value.Name) => options,
            _ => null
        };

        /// <summary>
        ///     Gets the text that writes the current value again, or <see langword="null" /> if only the objects without an ID have the value.
        /// </summary>
        public string? EditedText => member.Value switch
        {
            EnumValue enumeration => enumeration.Name,
            ForgeTypeIdValue typeId => typeId.Id,
            ObjectValue item => FindElementId(item.Text),
            NullValue => string.Empty,
            { } value => value.CompleteText,
            _ => null
        };

        /// <summary>
        ///     Adds the visible unit to a number.
        /// </summary>
        /// <param name="text">The text of a person.</param>
        /// <param name="unitSystem">The units of the window.</param>
        /// <returns>The text with a unit. Other texts are unchanged.</returns>
        /// <remarks>Revit converts a number without a unit from the units of the project.</remarks>
        public string AddUnit(string text, UnitSystem unitSystem)
        {
            if (unitSystem is UnitSystem.Project || member.Value is not QuantityValue quantity || !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                return text;
            }

            return text.Trim() + (quantity.FindUnit(quantity.Text) ?? (quantity.Text.Contains('\'') ? "'" : string.Empty));
        }
    }

    // The text of an element ends with its ID, for example "Interior - Partition, ID6515"
    private static string? FindElementId(string text)
    {
        return ElementIdPattern.Match(text) is { Success: true } match ? match.Groups["id"].Value : null;
    }

    [GeneratedRegex(@"(^|, )ID(?<id>\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex ElementIdPattern { get; }
}
