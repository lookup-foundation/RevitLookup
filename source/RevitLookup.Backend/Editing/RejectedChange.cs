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

using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Editing;

/// <summary>
///     Creates the errors of the changes that the model doesn't accept.
/// </summary>
internal static class RejectedChange
{
    /// <summary>
    ///     Creates the exception of a rejected change.
    /// </summary>
    /// <param name="message">The reason.</param>
    /// <returns>The exception, which the client receives as <see cref="RevitRejectedError" />.</returns>
    public static ContractException CreateException(string message)
    {
        return new ContractException(new RevitRejectedError { Messages = [message] });
    }

    /// <summary>
    ///     Creates the exception of a transaction that Revit rolled back.
    /// </summary>
    /// <param name="errors">The texts of the errors, or an empty list if a person canceled the change in a dialog of Revit.</param>
    /// <returns>The exception, which the client receives as <see cref="RevitRejectedError" />.</returns>
    public static ContractException CreateRollbackException(IReadOnlyList<string> errors)
    {
        return errors.Count == 0 ? CreateException("The change is canceled in Revit.") : new ContractException(new RevitRejectedError { Messages = errors });
    }

    /// <summary>
    ///     Describes a text that isn't a value of a member.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="name">The name of the member.</param>
    /// <returns>The reason.</returns>
    public static string DescribeInvalidValue(string text, string name)
    {
        return $"\"{text}\" is not a valid value of \"{name}\".";
    }
}
