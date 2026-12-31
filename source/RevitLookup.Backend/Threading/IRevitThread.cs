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

using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Backend.Threading;

/// <summary>
///     Defines a contract that starts work on the Revit thread and recognizes what blocks it.
/// </summary>
internal interface IRevitThread
{
    /// <summary>
    ///     Requests one call of the specified action at the next idle moment of Revit.
    /// </summary>
    /// <param name="action">The action to call on the Revit thread.</param>
    /// <returns><see langword="true" /> if Revit accepted the request; otherwise, <see langword="false" />.</returns>
    /// <remarks>Any thread can call the method. The method returns before the action starts.</remarks>
    bool TryPost(Action action);

    /// <summary>
    ///     Requests one call of an action that waits for the person, for example for a pick in a view.
    /// </summary>
    /// <param name="action">The action to call on the Revit thread.</param>
    /// <returns><see langword="true" /> if Revit accepted the request; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     Any thread can call the method. The method returns before the action starts.
    ///     An action of <see cref="TryPost" /> waits until this action ends.
    /// </remarks>
    bool TryPostInteraction(Action action);

    /// <summary>
    ///     Ends the action of <see cref="TryPostInteraction" /> as the Esc key does.
    /// </summary>
    /// <remarks>Any thread can call the method.</remarks>
    void CancelInteraction();

    /// <summary>
    ///     Returns the state of Revit that prevents the start of a posted action.
    /// </summary>
    /// <returns>The reason for the wait.</returns>
    /// <remarks>Any thread can call the method.</remarks>
    WaitReason GetWaitReason();
}
