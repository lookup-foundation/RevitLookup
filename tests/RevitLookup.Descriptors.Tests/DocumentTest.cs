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

using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using LookupEngine.Options;
using Nice3point.TUnit.Revit;

namespace RevitLookup.Descriptors.Tests;

/// <summary>
///     Represents a test of the descriptors that reads objects of a new project.
/// </summary>
internal abstract class DocumentTest : RevitApiTest
{
    /// <summary>
    ///     Gets the project. Each test has its own project.
    /// </summary>
    protected Document Document { get; private set; } = null!;

    [Before(Test)]
    public void CreateDocument()
    {
        Document = Application.NewProjectDocument(UnitSystem.Metric);
    }

    [After(Test)]
    public void CloseDocument()
    {
        Document.Close(saveModified: false);
    }

    /// <summary>
    ///     Reads an object with the descriptors of the library and the context of the project.
    /// </summary>
    protected DecomposedObject Decompose(object value)
    {
        return LookupComposer.Decompose(value, new DecomposeOptions<Document>
        {
            Context = Document,
            Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, RevitDescriptors.Default),
            EnableExtensions = true,
            EnableRedirection = true,
            IncludeUnsupported = true
        });
    }

    /// <summary>
    ///     Changes the project in a transaction.
    /// </summary>
    protected TResult Change<TResult>(Func<TResult> change)
    {
        using var transaction = new Transaction(Document, "Prepare the model");
        transaction.Start();
        var result = change();
        transaction.Commit();

        return result;
    }

    /// <summary>
    ///     Creates a wall on a new level.
    /// </summary>
    protected Wall CreateWall()
    {
        return Change(() =>
        {
            var level = Level.Create(Document, elevation: 0);
            return Wall.Create(Document, Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)), level.Id, structural: false);
        });
    }
}
