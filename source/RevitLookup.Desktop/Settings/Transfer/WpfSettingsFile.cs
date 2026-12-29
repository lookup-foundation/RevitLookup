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
using System.Text;
using System.Text.Json;
using Avalonia.Media;
using Microsoft.Extensions.Logging;

namespace RevitLookup.Desktop.Settings.Transfer;

/// <summary>
///     Represents a settings file of RevitLookup with WPF windows.
/// </summary>
/// <remarks>
///     The name of a nested value contains the names of its parents: <c>FaceSettings.Transparency</c>.
///     The names are case-insensitive.
/// </remarks>
internal sealed partial class WpfSettingsFile
{
    /// <summary>
    ///     The name of the file with the theme, the background, and the size of the window.
    /// </summary>
    public const string ApplicationFileName = "Application.json";

    /// <summary>
    ///     The name of the file with the filter of the members.
    /// </summary>
    public const string EngineFileName = "LookupEngine.json";

    /// <summary>
    ///     The name of the file with the looks of the shapes.
    /// </summary>
    public const string VisualizationFileName = "Visualization.json";

    private readonly string _filePath;
    private readonly ILogger _logger;
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

    private WpfSettingsFile(string filePath, ILogger logger)
    {
        _filePath = filePath;
        _logger = logger;
    }

    private delegate bool ValueParser<TValue>(string text, out TValue value);

    /// <summary>
    ///     Gets a value indicating whether the file exists and could not be read completely.
    /// </summary>
    public bool IsDamaged { get; private set; }

    /// <summary>
    ///     Reads the values of a file.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="logger">The logger of the unreadable values.</param>
    /// <returns>The values. A missing file has no values. A damaged file has the values before the damage.</returns>
    public static WpfSettingsFile Read(string filePath, ILogger logger)
    {
        var file = new WpfSettingsFile(filePath, logger);

        try
        {
            file.ReadValues();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            file.IsDamaged = exception is not (FileNotFoundException or DirectoryNotFoundException);
            LogReadFailed(logger, exception, filePath);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            // The reader throws an InvalidOperationException for a text with one half of a surrogate pair
            file.IsDamaged = true;
            LogDamaged(logger, exception, filePath, file._values.Count);
        }

        return file;
    }

    /// <summary>
    ///     Finds a switch.
    /// </summary>
    /// <param name="name">The name of the value.</param>
    /// <returns>The state, or <see langword="null" /> if the value is missing or unreadable.</returns>
    public bool? FindSwitch(string name)
    {
        return Find<bool>(name, bool.TryParse);
    }

    /// <summary>
    ///     Finds a number.
    /// </summary>
    /// <param name="name">The name of the value.</param>
    /// <returns>The finite number, or <see langword="null" /> if the value is missing or unreadable.</returns>
    public double? FindNumber(string name)
    {
        return Find(name, static (string text, out double number) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && double.IsFinite(number));
    }

    /// <summary>
    ///     Finds a member of an enumeration.
    /// </summary>
    /// <typeparam name="TValue">The type of the current value.</typeparam>
    /// <param name="name">The name of the value.</param>
    /// <param name="members">The names of the members in the file with the current values.</param>
    /// <returns>The current value, or <see langword="null" /> if the member is missing or unknown.</returns>
    public TValue? FindMember<TValue>(string name, IReadOnlyDictionary<string, TValue> members) where TValue : struct
    {
        return Find<TValue>(name, members.TryGetValue);
    }

    /// <summary>
    ///     Finds a color.
    /// </summary>
    /// <param name="name">The name of the value.</param>
    /// <returns>The opaque color, or <see langword="null" /> if a channel is missing or unreadable.</returns>
    /// <remarks>RevitLookup with WPF windows draws a color without its alpha channel, because the transparency is a separate value.</remarks>
    public Color? FindColor(string name)
    {
        if (FindNumber($"{name}.R") is { } red && FindNumber($"{name}.G") is { } green && FindNumber($"{name}.B") is { } blue)
        {
            return Color.FromRgb(ToChannel(red), ToChannel(green), ToChannel(blue));
        }

        return null;
    }

    private TValue? Find<TValue>(string name, ValueParser<TValue> parse) where TValue : struct
    {
        if (!_values.TryGetValue(name, out var text))
        {
            return null;
        }

        if (parse(text, out var value))
        {
            return value;
        }

        LogValueUnreadable(_logger, text, name, _filePath);

        return null;
    }

    private void ReadValues()
    {
        // Another program can write or replace the file during the read
        using var stream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var textReader = new StreamReader(stream);

        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(textReader.ReadToEnd()));
        reader.Read();
        if (reader.TokenType is not JsonTokenType.StartObject)
        {
            throw new JsonException("The content must be a JSON object.");
        }

        ReadObject(ref reader, parentName: "");

        // The reader throws an exception for a text after the object
        reader.Read();
    }

    private void ReadObject(ref Utf8JsonReader reader, string parentName)
    {
        while (reader.Read() && reader.TokenType is JsonTokenType.PropertyName)
        {
            var name = parentName + reader.GetString();
            reader.Read();

            switch (reader.TokenType)
            {
                case JsonTokenType.StartObject:
                    ReadObject(ref reader, $"{name}.");
                    break;
                case JsonTokenType.String:
                    _values[name] = reader.GetString()!;
                    break;
                default:
                    _values[name] = JsonElement.ParseValue(ref reader).GetRawText();
                    break;
            }
        }
    }

    private static byte ToChannel(double number)
    {
        return (byte)Math.Clamp(Math.Round(number), byte.MinValue, byte.MaxValue);
    }

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be read")]
    private static partial void LogReadFailed(ILogger logger, Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be parsed after {ValueCount} values")]
    private static partial void LogDamaged(ILogger logger, Exception exception, string filePath, int valueCount);

    [LoggerMessage(LogLevel.Warning, "Value {Text} of {Name} could not be converted from the settings {FilePath}")]
    private static partial void LogValueUnreadable(ILogger logger, string text, string name, string filePath);
}
