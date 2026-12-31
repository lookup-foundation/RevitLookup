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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Defines a contract that returns the parameters of the elements and assigns their values.
/// </summary>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal interface IRevitParameters
{
    /// <summary>
    ///     Gets the label of the data type with the values Yes and No in the language of Revit, for example <c>Ja/Nein</c>.
    /// </summary>
    string YesNoLabel { get; }

    /// <summary>
    ///     Returns the parameters that the Properties palette shows.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The parameters in the order of the palette, or an empty list if Revit rejects the request.</returns>
    IReadOnlyList<object> GetVisibleParameters(object element);

    /// <summary>
    ///     Returns all parameters of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The parameters, or an empty list if Revit rejects the request.</returns>
    IReadOnlyList<object> GetParameters(object element);

    /// <summary>
    ///     Returns the items of a collection of parameters.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The parameters, or an empty list if the object isn't such a collection or Revit rejects the request.</returns>
    IReadOnlyList<object> GetCollectionParameters(object value);

    /// <summary>
    ///     Returns the element of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The element, or <see langword="null" /> if the parameter has none.</returns>
    object? GetElement(object parameter);

    /// <summary>
    ///     Finds a value of <c>BuiltInParameter</c>.
    /// </summary>
    /// <param name="name">The name of the value. The case of the letters has no effect.</param>
    /// <returns>The value, or <see langword="null" /> if the enumeration doesn't contain the name.</returns>
    object? ParseBuiltInParameter(string name);

    /// <summary>
    ///     Finds a built-in parameter of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="builtInParameter">The value that <see cref="ParseBuiltInParameter" /> returned.</param>
    /// <returns>The parameter, or <see langword="null" /> if the element doesn't have it.</returns>
    object? FindBuiltInParameter(object element, object builtInParameter);

    /// <summary>
    ///     Finds a shared parameter of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="guid">The GUID of the parameter.</param>
    /// <returns>The parameter, or <see langword="null" /> if the element doesn't have it.</returns>
    object? FindSharedParameter(object element, Guid guid);

    /// <summary>
    ///     Finds a parameter of an element by its name.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The name in the language of Revit.</param>
    /// <returns>One of the parameters with the name, or <see langword="null" /> if the element has none.</returns>
    object? FindParameter(object element, string name);

    /// <summary>
    ///     Finds all parameters of an element with one name.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The name in the language of Revit.</param>
    /// <returns>The parameters.</returns>
    IReadOnlyList<object> FindParameters(object element, string name);

    /// <summary>
    ///     Returns the ID of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The ID, which is unique among the parameters of one element.</returns>
    long GetId(object parameter);

    /// <summary>
    ///     Returns the name of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The name in the language of Revit.</returns>
    string GetName(object parameter);

    /// <summary>
    ///     Returns the declaration of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The declaration.</returns>
    ParameterDefinition GetDefinition(object parameter);

    /// <summary>
    ///     Reads the value that a parameter stores.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The value in the internal unit.</returns>
    ParameterContent ReadContent(object parameter);

    /// <summary>
    ///     Returns the text of a value that isn't a text.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The text that Revit shows, or <see langword="null" /> if Revit has no text for the value.</returns>
    string? GetText(object parameter);

    /// <summary>
    ///     Converts the text of a number with a unit.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="specification">The specification of the parameter.</param>
    /// <param name="text">The text in the units of the project.</param>
    /// <param name="number">When this method returns, contains the number in the internal unit if the text is valid.</param>
    /// <param name="reason">When this method returns, contains the message of Revit if the text isn't valid and Revit states the reason.</param>
    /// <returns><see langword="true" /> if the text is a number with a suitable unit; otherwise, <see langword="false" />.</returns>
    bool TryParseNumber(object parameter, object specification, string text, out double number, out string? reason);

    /// <summary>
    ///     Assigns a value to a parameter in the open transaction.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="value">The <see cref="string" />, the <see cref="double" /> in the internal unit, the <see cref="int" />, or the ID of an element as a <see cref="long" />.</param>
    /// <returns><see langword="true" /> if the parameter has the new value; otherwise, <see langword="false" />.</returns>
    bool TryWrite(object parameter, object value);

    /// <summary>
    ///     Assigns the value with a text that Revit shows, in the open transaction.
    /// </summary>
    /// <param name="parameter">The parameter that stores an integer.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true" /> if the parameter has the new value; otherwise, <see langword="false" />.</returns>
    bool TryWriteText(object parameter, string text);
}
