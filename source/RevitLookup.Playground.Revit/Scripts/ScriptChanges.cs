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
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Scripts;

/// <summary>
///     Represents the transactions of one script.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="document">The document of the script, or <see langword="null" /> if no document is open.</param>
/// <param name="onFailure">The method that receives the messages about the rejected transactions.</param>
internal sealed class ScriptChanges(EmulatedRevit revit, SampleDocument? document, Action<FailureOutput> onFailure)
{
    private const string TransactionName = "Edit parameters";

    private readonly Stack<(SampleElement Element, SampleParameter Parameter, SampleValue PreviousValue)> _changes = [];

    /// <summary>
    ///     Finds an element of the document.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The element.</returns>
    /// <exception cref="ArgumentException">The document has no element with the ID.</exception>
    public SampleElement FindElement(long elementId)
    {
        return document?.FindElement(elementId) ?? throw new ArgumentException($"The document has no element '{elementId.ToString(CultureInfo.InvariantCulture)}'.");
    }

    /// <summary>
    ///     Gets the elements of a category.
    /// </summary>
    /// <param name="category">The name of the category.</param>
    /// <returns>The elements in the order of the document.</returns>
    public IReadOnlyList<SampleElement> GetElements(string category)
    {
        return document is null ? [] : [..document.GetElements(category)];
    }

    /// <summary>
    ///     Writes a parameter in a transaction.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="text">The value in the units of the project.</param>
    /// <returns><see langword="true" /> if the emulated Revit committed the transaction; otherwise, <see langword="false" />.</returns>
    /// <exception cref="ArgumentException">The element or the parameter doesn't exist, or the parameter doesn't accept the value.</exception>
    public bool SetParameter(long elementId, string name, string text)
    {
        var element = FindElement(elementId);
        var parameter = SampleParameter.Find(element.Parameters, name) ?? throw new ArgumentException($"The element has no parameter '{name}'.");

        if (parameter.IsReadOnly || !parameter.TryParse(text, out var value))
        {
            throw new ArgumentException($"The parameter '{name}' doesn't accept the value '{text}'.");
        }

        try
        {
            revit.Commit(() =>
            {
                _changes.Push((element, parameter, parameter.Value));
                parameter.Value = value.Value;

                return new ModelTransaction { Name = TransactionName, ModifiedElements = [element] };
            });

            return true;
        }
        catch (ContractException exception) when (exception.Error is RevitRejectedError { Messages: var messages })
        {
            onFailure.Invoke(new FailureOutput { Text = string.Join(Environment.NewLine, messages), IsRolledBack = true });

            return false;
        }
    }

    /// <summary>
    ///     Undoes the changes.
    /// </summary>
    /// <returns><see langword="true" /> if the script changed the document; otherwise, <see langword="false" />.</returns>
    public bool RollBack()
    {
        if (_changes.Count == 0)
        {
            return false;
        }

        var elements = _changes.Select(static change => change.Element).Distinct().ToArray();

        foreach (var (_, parameter, previousValue) in _changes)
        {
            parameter.Value = previousValue;
        }

        revit.ReportChange(new ModelTransaction { Name = TransactionName, ModifiedElements = elements });

        return true;
    }
}
