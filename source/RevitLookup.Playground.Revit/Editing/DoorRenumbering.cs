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
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Editing;

/// <summary>
///     Represents a command of another add-in, which changes the marks of the doors.
/// </summary>
internal static class DoorRenumbering
{
    /// <summary>
    ///     Numbers the doors of the lowest level that has doors, from 101.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <exception cref="ContractException">Revit rolls back the transactions.</exception>
    public static void Run(EmulatedRevit revit)
    {
        revit.Run(() => revit.Session.Document?.GetElements("Doors").GroupBy(static door => door.Level).FirstOrDefault() is { } doors ? revit.Commit(() => Renumber(doors.ToArray())) : null);
    }

    private static ModelTransaction Renumber(IReadOnlyList<SampleElement> doors)
    {
        var restorations = doors.Select(static (door, index) => door.Parameters.First(static parameter => parameter.Name == SampleParameter.MarkName).Write($"{index + 101}")).ToArray();

        return new ModelTransaction { Name = "Renumber doors", ModifiedElements = doors, CalledFrom = "DoorTools.RenumberCommand.Execute", Undo = () => Array.ForEach(restorations, static restore => restore.Invoke()) };
    }
}
