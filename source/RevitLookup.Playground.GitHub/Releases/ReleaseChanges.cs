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

using Bogus;

namespace RevitLookup.Playground.GitHub.Releases;

/// <summary>
///     Generates the texts of the emulated releases.
/// </summary>
/// <remarks>Every run generates the same texts.</remarks>
internal sealed class ReleaseChanges
{
    private readonly Faker _faker = new() { Random = new Randomizer(1) };

    /// <summary>
    ///     Creates a sentence about the complete release.
    /// </summary>
    /// <returns>The sentence.</returns>
    public string CreateIntroduction()
    {
        return _faker.Hacker.Phrase();
    }

    /// <summary>
    ///     Creates a picture from Lorem Picsum.
    /// </summary>
    /// <returns>The picture in Markdown.</returns>
    public string CreatePicture()
    {
        return $"![{_faker.Commerce.ProductName()}]({_faker.Image.PicsumUrl(width: 960, height: 540)})";
    }

    /// <summary>
    ///     Creates a list of new features with a name, a description, and a link.
    /// </summary>
    /// <param name="minimum">The smallest number of features.</param>
    /// <param name="maximum">The largest number of features.</param>
    /// <returns>The list in Markdown.</returns>
    public string CreateFeatures(int minimum, int maximum)
    {
        return CreateList(minimum, maximum, () => $"**{_faker.Commerce.ProductName()}**. {_faker.Hacker.Phrase()} [{_faker.Company.CompanyName()}]({_faker.Internet.UrlWithPath(protocol: "https", domain: "example.com")})");
    }

    /// <summary>
    ///     Creates a list of changes.
    /// </summary>
    /// <param name="groups">The first word of a change, and the smallest and the largest number of the changes with this word.</param>
    /// <returns>The list in Markdown.</returns>
    public string CreateChanges(params (string Verb, int Minimum, int Maximum)[] groups)
    {
        return string.Join('\n', groups.Select(group => CreateList(group.Minimum, group.Maximum, () => $"{group.Verb} the {_faker.Hacker.Adjective()} `{_faker.Hacker.Abbreviation()}` {_faker.Hacker.Noun()}{CreateEnd()}")).Where(static list => list.Length > 0));
    }

    private string CreateList(int minimum, int maximum, Func<string> createItem)
    {
        return string.Join('\n', _faker.Make(_faker.Random.Int(minimum, maximum), () => $"- {createItem()}"));
    }

    // The example repository of GitHub contains issues with these numbers
    private string CreateEnd()
    {
        return _faker.Random.Bool() ? $" {ReleaseNotes.RepositoryUrl}/issues/{_faker.Random.Int(min: 1, max: 500)}" : ".";
    }
}
