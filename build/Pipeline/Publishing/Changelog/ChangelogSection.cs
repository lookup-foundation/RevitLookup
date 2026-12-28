using System.Text.RegularExpressions;

namespace Build.Pipeline.Publishing.Changelog;

/// <summary>
///     Provides the section of a version in the changelog.
/// </summary>
internal static class ChangelogSection
{
    private const string HeadingPrefix = "# ";

    /// <summary>
    ///     Finds the text below the first-level heading that contains the specified version.
    /// </summary>
    /// <param name="changelog">The content of the changelog.</param>
    /// <param name="version">The version of the release.</param>
    /// <returns>The text before the next first-level heading, or <see langword="null" /> if the changelog has no heading of the version or the section is empty.</returns>
    /// <example>The version <c>2027.0.4</c> matches the heading <c># **2027.0.4**</c> and does not match <c># **2027.0.4-preview.1**</c>.</example>
    public static string? Find(string changelog, string version)
    {
        var headingPattern = $@"(?<![\w.-]){Regex.Escape(version)}(?![\w.-])";
        var section = changelog
            .ReplaceLineEndings("\n")
            .Split('\n')
            .SkipWhile(line => !line.StartsWith(HeadingPrefix, StringComparison.Ordinal) || !Regex.IsMatch(line, headingPattern))
            .Skip(1)
            .TakeWhile(line => !line.StartsWith(HeadingPrefix, StringComparison.Ordinal));

        var text = string.Join('\n', section).Trim();

        return text.Length > 0 ? text : null;
    }
}
