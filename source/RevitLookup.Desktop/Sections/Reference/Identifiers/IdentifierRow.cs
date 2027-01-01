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

using System.Collections;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Identifiers;

namespace RevitLookup.Desktop.Sections.Reference.Identifiers;

/// <summary>
///     Represents an identifier of the Revit API.
/// </summary>
/// <param name="className">The name of the class that declares the identifier.</param>
/// <param name="identifier">The identifier without its label.</param>
/// <remarks>All windows share one instance. The label appears when Revit returns it.</remarks>
internal sealed class IdentifierRow(string className, ApiIdentifier identifier) : ObservableObject
{
    private const string ParameterClass = "BuiltInParameter";
    private const string CategoryClass = "BuiltInCategory";

    private ApiIdentifier _identifier = identifier;

    /// <summary>
    ///     Gets the comparer of the names.
    /// </summary>
    public static IComparer NameComparer { get; } = CreateComparer(static row => row.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the comparer of the classes.
    /// </summary>
    public static IComparer ClassComparer { get; } = CreateComparer(static row => row.ClassName, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the comparer of the labels.
    /// </summary>
    public static IComparer LabelComparer { get; } = CreateComparer(static row => row.Label, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the comparer of the values. The numbers precede the texts.
    /// </summary>
    public static IComparer ValueComparer { get; } = CreateComparer(static row => (Number: row.Number ?? long.MaxValue, Text: row.Value), Comparer<(long Number, string? Text)>.Create(static (left, right) => left.Number == right.Number ? StringComparer.OrdinalIgnoreCase.Compare(left.Text, right.Text) : left.Number.CompareTo(right.Number)));

    /// <summary>
    ///     Gets the name of the class that declares the identifier.
    /// </summary>
    public string ClassName { get; } = className;

    /// <summary>
    ///     Gets the name of the class with its namespace.
    /// </summary>
    public string FullClassName => $"Autodesk.Revit.DB.{ClassName}";

    /// <summary>
    ///     Gets the name of the identifier in its class.
    /// </summary>
    public string Name => _identifier.Name;

    /// <summary>
    ///     Gets the name in the user interface of Revit, or <see langword="null" /> if Revit has none or hasn't returned it.
    /// </summary>
    public string? Label => _identifier.Label;

    /// <summary>
    ///     Gets the number or the type ID, or <see langword="null" /> if Revit hasn't returned it.
    /// </summary>
    public string? Value => _identifier.Value;

    /// <summary>
    ///     Gets a value indicating whether Revit returned the label and the value.
    /// </summary>
    public bool IsRead { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="Value" /> is a text that Revit hasn't returned.
    /// </summary>
    public bool IsValuePending => !IsRead && Value is null;

    /// <summary>
    ///     Gets the expression that returns the identifier in the code of an add-in.
    /// </summary>
    public string Code => $"{ClassName}.{Name}";

    /// <summary>
    ///     Gets a value indicating whether the identifier names a parameter.
    /// </summary>
    public bool IsParameter => ClassName is ParameterClass;

    /// <summary>
    ///     Gets a value indicating whether the identifier names a category.
    /// </summary>
    public bool IsCategory => ClassName is CategoryClass;

    private long? Number { get; } = long.TryParse(identifier.Value, CultureInfo.InvariantCulture, out var number) ? number : null;

    /// <summary>
    ///     Shows the label and the value.
    /// </summary>
    /// <param name="content">The identifier that Revit returned.</param>
    public void Load(ApiIdentifier content)
    {
        _identifier = content;
        IsRead = true;
        OnPropertyChanged(string.Empty);
    }

    private static Comparer<IdentifierRow> CreateComparer<TValue>(Func<IdentifierRow, TValue> select, IComparer<TValue> comparer)
    {
        return Comparer<IdentifierRow>.Create((left, right) => comparer.Compare(select(left), select(right)));
    }
}
