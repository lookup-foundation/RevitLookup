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

using Nice3point.TUnit.Revit;

namespace RevitLookup.Descriptors.Tests;

/// <summary>
///     Represents the tests that each implementation of an interface for the calls of the Revit API passes, with a project in the window of Revit.
/// </summary>
internal abstract class RevitContract : RevitApiUiTest
{
    /// <summary>
    ///     Gets the project of the test.
    /// </summary>
    protected WindowProject Project { get; private set; } = null!;

    [Before(Test)]
    public void OpenProject()
    {
        Project = new WindowProject(UiApplication);
    }

    [After(Test)]
    public void ReleaseProject()
    {
        Project.Dispose();
    }

    /// <summary>
    ///     Calls the interface. The test already runs on the thread of Revit.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="call">The function with the calls.</param>
    /// <returns>The result of the function.</returns>
    protected static TResult Run<TResult>(Func<TResult> call)
    {
        return call.Invoke();
    }
}
