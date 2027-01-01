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
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Editing;

/// <summary>
///     Runs the commands that change the document of the emulated Revit.
/// </summary>
public static class ModelCommands
{
    private static readonly EmulatedTransactions Transactions = new();

    /// <summary>
    ///     Renumbers the doors of one level as an add-in does.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <exception cref="ContractException">Revit rejected the change.</exception>
    public static void RenumberDoors(EmulatedRevit revit)
    {
        revit.Run(() =>
        {
            if (revit.Session.ActiveDocument?.GetElements("Doors").GroupBy(static door => door.Level).FirstOrDefault() is not { } doors)
            {
                return;
            }

            Transactions.RunInTransaction(revit.Session.ActiveDocument.Object, "Renumber doors", () =>
            {
                revit.Session.ActiveDocument.OpenTransaction!.CalledFrom = "DoorTools.RenumberCommand.Execute";

                foreach (var (index, door) in doors.Index())
                {
                    door.Object.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)!.Set($"{index + 101}");
                }

                return true;
            });
        });
    }

    /// <summary>
    ///     Deletes elements as a person does in a view of Revit.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <param name="elements">One or more elements of one document.</param>
    /// <exception cref="ContractException">Revit rejected the change.</exception>
    public static void Delete(EmulatedRevit revit, IReadOnlyList<SampleElement> elements)
    {
        revit.Run(() => Transactions.RunInTransaction(elements[0].Document.Object, elements is [var element] ? $"Delete {element.DisplayName}" : "Delete Selection", () =>
        {
            elements[0].Document.Delete(elements);

            return true;
        }));
    }
}
