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

using Avalonia.Logging;

namespace RevitLookup.Desktop.Testing.Headless;

/// <summary>
///     Records the warnings of Avalonia about the bindings of a window.
/// </summary>
/// <remarks>
///     Avalonia writes an exception or a path through <see langword="null" /> only to its log and assigns the default value to the property.
///     A path that can be <see langword="null" /> contains the null-conditional operator, for example <c>Content?.Failure</c>.
/// </remarks>
internal sealed class BindingErrorSink : ILogSink
{
    private readonly List<string> _errors = [];

    /// <summary>
    ///     Gets the warnings in the order of the log.
    /// </summary>
    public IReadOnlyList<string> Errors => _errors;

    /// <inheritdoc />
    public bool IsEnabled(LogEventLevel level, string area)
    {
        return level >= LogEventLevel.Warning && area == LogArea.Binding;
    }

    /// <inheritdoc />
    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        Log(level, area, source, messageTemplate, []);
    }

    /// <inheritdoc />
    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
        {
            _errors.Add($"{source}: {messageTemplate} ({string.Join(", ", propertyValues)})");
        }
    }
}
