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

using System.Text;
using Bogus;

namespace Autodesk.Revit.Samples;

/// <summary>The texts with different lengths and characters.</summary>
/// <remarks>RevitLookup reads the methods without arguments only in the classes of .NET and in the namespaces whose names start with <c>Autodesk.Revit</c>.</remarks>
public class TextSample
{
    private const int LongTextLength = 20_000;

    internal TextSample(string name, Faker faker)
    {
        Name = name;
        Text = faker.Lorem.Sentence();
        MultilineText = faker.Lorem.Paragraphs(3, "\r\n");
        LongText = CreateLongText(faker);
        FilePath = $@"C:\Users\Public\Documents\Autodesk\RVT 2027\Libraries\English\US\Structural Framing\Steel\W Shapes {faker.Random.Int(100, 900)}.rfa";
        Address = new Uri(faker.Internet.UrlWithPath());
    }

    public string Name { get; }
    public string Text { get; }
    public string? MissingText => null;
    public string EmptyText => string.Empty;
    public string BlankText => "    ";
    public string SpecialCharacters => "Ø 25 mm, 45°, ±0.5, m², \"quotes\", <tags>, стена, 壁, 🏠";
    public string MultilineText { get; }
    public string LongText { get; }
    public string FilePath { get; }
    public Uri Address { get; }

    private static string CreateLongText(Faker faker)
    {
        var text = new StringBuilder(LongTextLength);

        while (text.Length < LongTextLength)
        {
            text.Append(faker.Lorem.Sentence()).Append(' ');
        }

        return text.ToString(0, LongTextLength);
    }
}
