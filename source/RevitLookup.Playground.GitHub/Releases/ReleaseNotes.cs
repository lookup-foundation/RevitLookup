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
using Bogus;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Playground.GitHub.Releases;

/// <summary>
///     Creates the notes of the emulated releases.
/// </summary>
/// <remarks>The same version has the same notes in every run.</remarks>
internal static class ReleaseNotes
{
    // The window shows a data address without a network
    private const string LargePictureUrl = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAABkAAAAOEAQMAAADDg2/hAAAABlBMVEXr8voAWp5VKKztAAADB0lEQVR42u3d0QnAMAgFQM3+O7cLlKSEQsTeGyBw6O+L42qSEU0CAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgLyMSQ3E1krVgsEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBGQOWV/4eH7g9N0RqwUCAgICAgICAgICAgICAgICAgICAgICsgt58aOWiYCAgICAgICAgICAgICAgICAgICAgICAxL/6I7MWiYmAgICAgICAgICAgICAgICAgICAgICAgHTsj9RukVgtEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBCQvpA8HBMBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEpkxtPt5kXM4r3gAAAAABJRU5ErkJggg==";
    private const string SmallPictureUrl = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAGAAAAAwAQMAAADU2O2MAAAABlBMVEXr8voAWp5VKKztAAAAKklEQVR42mP6jwSYGJDAEOUwIgGaWgoJMtp7DuIVctwGdh4d3AZ2HpF6ANlvG2Fo36p+AAAAAElFTkSuQmCC";
    private const string PublishedPictureUrl = "https://github.com/user-attachments/assets/43afb300-12fb-400e-bf88-2c2eccbe4a08";
    private const string RepositoryUrl = "https://github.com/lookup-foundation/RevitLookup";
    private const string TypeName = "System.Collections.Generic.IReadOnlyDictionary<Autodesk.Revit.DB.BuiltInCategory,System.Collections.Generic.IReadOnlyList<Autodesk.Revit.DB.FamilyInstance>>";

    /// <summary>
    ///     Creates long notes with every Markdown element of a release on GitHub.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    /// <returns>The notes.</returns>
    public static string CreateComplete(ReleaseVersion version)
    {
        var text = new SampleText(version);

        return $"""
                # {text.Title()}

                {text.Sentence()} **{text.Words()}**, *{text.Words()}*, ***{text.Words()}***, ~~{text.Words()}~~, and `{text.Word()}`.
                {text.Sentence()}<br>{text.Sentence()}

                {text.Paragraph()}

                <img width="1600" height="900" alt="{text.Words()}" src="{LargePictureUrl}" />

                ## {text.Title()}

                - {text.Sentence()}
                - **{text.Words()}**: {text.Paragraph()}
                    - {text.Sentence()}
                        - {text.Sentence()}
                - [{text.Words()}]({RepositoryUrl}/wiki)
                - {RepositoryUrl}/wiki
                - {text.Sentence()} {text.Issue()}
                - The logs are in `{text.FilePath()}`. {text.Sentence()}

                {text.Paragraph()}

                ### {text.Title()}

                1. {text.Sentence()}
                2. {text.Paragraph()}
                    1. {text.Sentence()}
                    2. {text.Sentence()}
                3. {text.Sentence()}

                #### {text.Title()}

                - [x] {text.Sentence()}
                - [x] {text.Paragraph()}
                - [ ] {text.Sentence()}

                ##### {text.Title()}

                | {text.Word()} | {text.Word()} | {text.Word()} |
                |:--------------|:-------------:|--------------:|
                | {text.Words()} | `{text.Word()}` | {text.Number()} |
                | {text.Sentence()} | **{text.Word()}** | {text.Number()} |
                | {text.Word()}<br>{text.Word()} | | {text.Number()} |

                ###### {text.Title()}

                > {text.Paragraph()}
                >
                > > {text.Sentence()}

                > [!NOTE]
                > {text.Sentence()}

                > [!WARNING]
                > {text.Paragraph()}

                ```csharp
                // {text.Sentence()}
                var walls = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Walls);
                var names = walls.Select(wall => wall.Name).Distinct();
                ```

                ![{text.Words()}]({PublishedPictureUrl})

                <img width="96" height="48" alt="{text.Words()}" src="{SmallPictureUrl}" />

                ---

                **Full changelog**: {RepositoryUrl}/compare/0.9.0...{version}
                """;
    }

    /// <summary>
    ///     Creates long notes with paragraphs, wide elements, and words that are longer than a line.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    /// <returns>The notes.</returns>
    public static string CreateWide(ReleaseVersion version)
    {
        var text = new SampleText(version);

        return $"""
                {text.Paragraph()}

                {text.Paragraph()}

                ## {text.Title()}

                {text.Paragraph()}
                The method returns {TypeName}, and the files are in {text.FilePath()}.

                - {text.Paragraph()}
                - `{TypeName}`
                - {RepositoryUrl}/issues?q=is%3Aissue+is%3Aclosed+label%3Abug+milestone%3A{version}+sort%3Aupdated-desc+{string.Join('+', Enumerable.Range(1, 6).Select(_ => text.Number()))}&page=2
                - {text.Sentence()}

                ```csharp
                {TypeName} instances = new FilteredElementCollector(document).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().GroupBy(instance => instance.Category.BuiltInCategory).ToDictionary();
                ```

                ## {text.Title()}

                | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} |
                |---|---|---|---|---|---|---:|
                | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Number()} |
                | {text.Words()} | `{text.FilePath()}` | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Number()} |
                | {text.Sentence()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Words()} | {text.Number()} |

                {text.Paragraph()}

                ## {text.Title()}

                {text.Paragraph()}

                {text.Paragraph()}

                ![{text.Words()}]({LargePictureUrl})

                {text.Paragraph()}
                """;
    }

    /// <summary>
    ///     Creates notes of a middle length: two groups of changes.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    /// <returns>The notes.</returns>
    public static string CreateGroups(ReleaseVersion version)
    {
        var text = new SampleText(version);

        return $"""
                {text.Paragraph()}

                ## Improvements

                - {text.Paragraph()}
                - {text.Sentence()} {text.Issue()}

                  ![{text.Words()}]({SmallPictureUrl})
                - {text.Sentence()}
                - {text.Sentence()} {text.Issue()}

                ## Bugs

                - {text.Sentence()} {text.Issue()}
                - {text.Sentence()}
                - {text.Paragraph()}
                """;
    }

    /// <summary>
    ///     Creates the notes of a small release: a list of changes.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    /// <returns>The notes.</returns>
    public static string CreateList(ReleaseVersion version)
    {
        var text = new SampleText(version);

        return string.Join('\n', Enumerable.Range(1, 5).Select(_ => $"- {text.Sentence()} {text.Issue()}"));
    }

    /// <summary>
    ///     Generates the texts of one release.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    private sealed class SampleText(ReleaseVersion version)
    {
        private readonly Faker _faker = new() { Random = new Randomizer(version.Major * 100 + version.Minor * 10 + version.Patch) };

        public string Word() => _faker.Hacker.Noun();

        public string Words() => $"{_faker.Hacker.Adjective()} {_faker.Hacker.Noun()}";

        public string Title() => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(_faker.Hacker.Verb()) + $" the {Words()}";

        public string Sentence()
        {
            var phrase = _faker.Hacker.Phrase().Replace('!', '.');

            return $"{char.ToUpperInvariant(phrase[0])}{phrase[1..]}";
        }

        public string Paragraph() => string.Join(' ', Enumerable.Range(1, 4).Select(_ => Sentence()));

        public string Issue() => $"{RepositoryUrl}/issues/{_faker.Random.Int(min: 1, max: 500)}";

        public string Number() => _faker.Random.Int(min: 1, max: 1000).ToString(CultureInfo.InvariantCulture);

        public string FilePath() => $@"C:\Users\{_faker.Internet.UserName()}\AppData\Local\LookupFoundation\RevitLookup\2027\Logs\RevitLookup.Desktop.log";
    }
}
