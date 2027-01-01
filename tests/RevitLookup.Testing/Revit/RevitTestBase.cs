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

namespace RevitLookup.Testing.Revit;

/// <summary>
///     Represents the tests that each implementation of an interface for the calls of the Revit API passes.
/// </summary>
/// <remarks>The tests in a real Revit have a separate class of this name, because a test in the window of Revit derives from the class <c>RevitApiUiTest</c> of Nice3point.TUnit.Revit.</remarks>
internal abstract class RevitTestBase
{
    /// <summary>
    ///     Calls the interface on the thread of the implementation.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="call">The function with the calls.</param>
    /// <returns>The result of the function.</returns>
    protected virtual TResult Run<TResult>(Func<TResult> call)
    {
        return call.Invoke();
    }
}
