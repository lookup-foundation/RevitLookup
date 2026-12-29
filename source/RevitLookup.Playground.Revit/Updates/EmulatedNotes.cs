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

using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Creates the notes of the emulated releases.
/// </summary>
internal static class EmulatedNotes
{
    // The window shows a data address without a network
    private const string PictureUrl = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAUAAAAB4AgMAAAD+oMNNAAAADFBMVEUPbL0QfBD3YwzRNDjV6nkbAAAAQklEQVR42u3MMQEAMAwDoJicyZrsDOTtBwJIildMsUWEQqFQKBQKhUKhUCgUCoVCoVAoFAqFQqFQKBQKhUKhUHgZfp7qrk9tbdAAAAAAAElFTkSuQmCC";

    /// <summary>
    ///     Creates the notes with every Markdown element of a release on GitHub.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    /// <returns>The notes. The same version gives the same notes in every run.</returns>
    public static string Create(string version)
    {
        var random = SampleRandom.Create($"Release notes/{version}");

        return $"""
                # {Title()}

                {Sentence()} **{Words()}**, *{Words()}*, ***{Words()}***, ~~{Words()}~~, and `{Word()}`.
                {Sentence()}<br>{Sentence()}

                {Paragraph()} {Paragraph()}

                ## {Title()}

                - {Sentence()}
                - **{Words()}**: {Paragraph()}
                    - {Sentence()}
                        - {Sentence()}
                - [{Words()}](https://github.com/lookup-foundation/RevitLookup/wiki)
                - https://github.com/lookup-foundation/RevitLookup/wiki
                - {Sentence()} https://github.com/lookup-foundation/RevitLookup/issues/{random.Int(min: 1, max: 500)}

                ### {Title()}

                1. {Sentence()}
                2. {Sentence()}
                    1. {Sentence()}
                    2. {Sentence()}
                3. {Sentence()}

                #### {Title()}

                - [x] {Sentence()}
                - [ ] {Sentence()}

                ##### {Title()}

                | {Word()} | {Word()} | {Word()} |
                |:---------|:--------:|---------:|
                | {Words()} | `{Word()}` | {random.Int(min: 1, max: 1000)} |
                | {Sentence()} | **{Word()}** | {random.Int(min: 1, max: 1000)} |
                | {Word()}<br>{Word()} | | {random.Int(min: 1, max: 1000)} |

                ###### {Title()}

                > {Sentence()}
                >
                > > {Sentence()}

                > [!WARNING]
                > {Sentence()}

                ```csharp
                var {Word()} = document.GetElement(new ElementId({random.Int(min: 1, max: 1000000)})); // {Paragraph()}
                ```

                ![{Words()}]({PictureUrl})

                ![{Words()}](https://github.com/user-attachments/assets/43afb300-12fb-400e-bf88-2c2eccbe4a08)

                <img width="96" height="96" alt="{Words()}" src="{PictureUrl}" />

                ---

                {string.Concat(Enumerable.Repeat(Word(), 40))}
                """;

        string Word() => random.Faker.Lorem.Word();
        string Words() => string.Join(' ', random.Faker.Lorem.Words());
        string Title() => random.Faker.Lorem.Sentence(wordCount: 3).TrimEnd('.');
        string Sentence() => random.Faker.Lorem.Sentence();
        string Paragraph() => random.Faker.Lorem.Paragraph();
    }

    /// <summary>
    ///     Creates the notes of a small release: a list of changes and a link to the commits.
    /// </summary>
    /// <param name="version">The version of the release.</param>
    /// <returns>The notes. The same version gives the same notes in every run.</returns>
    public static string CreateShort(string version)
    {
        var random = SampleRandom.Create($"Release notes/{version}");

        return $"""
                - {Sentence()}
                - {Sentence()} `{random.Faker.Lorem.Word()}` https://github.com/lookup-foundation/RevitLookup/issues/{random.Int(min: 1, max: 500)}
                - {Sentence()} **{random.Faker.Lorem.Word()}**

                **Full changelog**: https://github.com/lookup-foundation/RevitLookup/releases/tag/{version}
                """;

        string Sentence() => random.Faker.Lorem.Sentence();
    }
}
