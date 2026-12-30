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
    private const string RepositoryUrl = "https://github.com/lookup-foundation/RevitLookup";

    /// <summary>
    ///     Creates the notes of a large release: an introduction with a picture, new features, improvements, and bugs.
    /// </summary>
    /// <param name="changes">The generator of the changes.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="previousVersion">The version of the release before it.</param>
    /// <returns>The notes in Markdown.</returns>
    public static string CreateLarge(ReleaseChanges changes, ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"""
                RevitLookup evaluates a method that can change the model only on your request.
                Open the context menu of the member and select **Evaluate**, or press `F8`.

                ![The command Evaluate in the context menu of a member](https://github.com/user-attachments/assets/43afb300-12fb-400e-bf88-2c2eccbe4a08)

                ## General

                {changes.CreateList((changes.Introduce, 3, 4))}

                ## Improvements

                {changes.CreateList((changes.Add, 3, 5), (changes.Improve, 3, 4), (changes.Change, 1, 2), (changes.Update, 1, 2), (changes.Disable, 1, 1))}

                ## Bugs

                {changes.CreateList((changes.Fix, 5, 7))}

                {CreateComparisonLink(version, previousVersion)}
                """;
    }

    /// <summary>
    ///     Creates the notes of a middle length: an introduction, improvements, and bugs.
    /// </summary>
    /// <param name="changes">The generator of the changes.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="previousVersion">The version of the release before it.</param>
    /// <returns>The notes in Markdown.</returns>
    public static string CreateGroups(ReleaseChanges changes, ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"""
                {changes.CreateIntroduction()}

                ## Improvements

                {changes.CreateList((changes.Introduce, 1, 1), (changes.Add, 1, 2), (changes.Improve, 1, 3), (changes.Change, 0, 1), (changes.Update, 1, 1))}

                ## Bugs

                {changes.CreateList((changes.Fix, 2, 4))}

                {CreateComparisonLink(version, previousVersion)}
                """;
    }

    /// <summary>
    ///     Creates the notes of a small release: only a list of changes.
    /// </summary>
    /// <param name="changes">The generator of the changes.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="previousVersion">The version of the release before it.</param>
    /// <returns>The notes in Markdown.</returns>
    public static string CreateList(ReleaseChanges changes, ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"""
                {changes.CreateList((changes.Add, 1, 2), (changes.Improve, 0, 1), (changes.Fix, 1, 3))}

                {CreateComparisonLink(version, previousVersion)}
                """;
    }

    private static string CreateComparisonLink(ReleaseVersion version, ReleaseVersion previousVersion)
    {
        return $"**Full changelog**: {RepositoryUrl}/compare/{previousVersion}...{version}";
    }
}
