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

namespace RevitLookup.Contracts.Updates.Releases;

/// <summary>
///     Represents the version of RevitLookup in an installer.
/// </summary>
/// <param name="Major">The year of Revit.</param>
/// <param name="Minor">The minor part of the version.</param>
/// <param name="Patch">The patch part of the version.</param>
/// <param name="IsPreview">A value indicating whether the version has a preview suffix.</param>
internal readonly record struct ReleaseVersion(int Major, int Minor, int Patch, bool IsPreview) : IComparable<ReleaseVersion>
{
    /// <inheritdoc />
    /// <remarks>A preview is earlier than the release with the same three parts.</remarks>
    public int CompareTo(ReleaseVersion other)
    {
        return (Major, Minor, Patch, !IsPreview).CompareTo((other.Major, other.Minor, other.Patch, !other.IsPreview));
    }

    /// <summary>
    ///     Parses a version.
    /// </summary>
    /// <param name="text">The text with three parts and an optional preview suffix.</param>
    /// <param name="version">When this method returns, contains the version if the text is valid.</param>
    /// <returns><see langword="true" /> if the text is a version; otherwise, <see langword="false" />.</returns>
    /// <example><c>2027.1.0-preview.2</c> is a preview of <c>2027.1.0</c>.</example>
    public static bool TryParse(ReadOnlySpan<char> text, out ReleaseVersion version)
    {
        version = default;

        var suffix = text.IndexOf('-');
        var numbers = suffix < 0 ? text : text[..suffix];

        Span<Range> parts = stackalloc Range[4];
        if (numbers.Split(parts, '.') != 3)
        {
            return false;
        }

        if (!TryParsePart(numbers[parts[0]], out var major) || !TryParsePart(numbers[parts[1]], out var minor) || !TryParsePart(numbers[parts[2]], out var patch))
        {
            return false;
        }

        version = new ReleaseVersion(major, minor, patch, suffix >= 0);

        return true;
    }

    /// <inheritdoc />
    /// <returns>The three parts without the preview suffix.</returns>
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");
    }

    private static bool TryParsePart(ReadOnlySpan<char> text, out int part)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out part);
    }
}
