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

using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Playground.GitHub.Releases;

/// <summary>
///     Creates the notes of the emulated releases.
/// </summary>
/// <remarks>The sections and the lines have the form of the published notes of RevitLookup.</remarks>
internal static class ReleaseNotes
{
    /// <summary>
    ///     The address of the example repository of GitHub.
    /// </summary>
    public const string RepositoryUrl = "https://github.com/octocat/Hello-World";

    /// <summary>
    ///     Creates the notes of a large release: an introduction with a picture, new features, improvements, and bugs.
    /// </summary>
    /// <param name="changes">The generator of the texts.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="previousVersion">The version of the release before it.</param>
    /// <returns>The notes in Markdown.</returns>
    public static string CreateLarge(ReleaseChanges changes, ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"""
                {changes.CreateIntroduction()}

                {changes.CreatePicture()}

                ## General

                {changes.CreateFeatures(minimum: 3, maximum: 4)}

                ## Improvements

                {changes.CreateChanges(("Added", 3, 5), ("Improved", 3, 4), ("Changed", 1, 2), ("Updated", 1, 2))}

                ## Bugs

                {changes.CreateChanges(("Fixed", 5, 7))}

                {CreateComparisonLink(version, previousVersion)}
                """;
    }

    /// <summary>
    ///     Creates the notes of a middle length: an introduction, improvements, and bugs.
    /// </summary>
    /// <param name="changes">The generator of the texts.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="previousVersion">The version of the release before it.</param>
    /// <returns>The notes in Markdown.</returns>
    public static string CreateGroups(ReleaseChanges changes, ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"""
                {changes.CreateIntroduction()}

                ## Improvements

                {changes.CreateFeatures(minimum: 1, maximum: 1)}
                {changes.CreateChanges(("Added", 1, 2), ("Improved", 1, 3), ("Changed", 0, 1), ("Updated", 1, 1))}

                ## Bugs

                {changes.CreateChanges(("Fixed", 2, 4))}

                {CreateComparisonLink(version, previousVersion)}
                """;
    }

    /// <summary>
    ///     Creates the notes of a small release: only a list of changes.
    /// </summary>
    /// <param name="changes">The generator of the texts.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="previousVersion">The version of the release before it.</param>
    /// <returns>The notes in Markdown.</returns>
    public static string CreateList(ReleaseChanges changes, ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"""
                {changes.CreateChanges(("Added", 1, 2), ("Improved", 0, 1), ("Fixed", 1, 3))}

                {CreateComparisonLink(version, previousVersion)}
                """;
    }

    private static string CreateComparisonLink(ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"**Full changelog**: {RepositoryUrl}/compare/{previousVersion}...{version}";
    }
}
