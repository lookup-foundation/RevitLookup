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

using RevitLookup.Contracts.Background;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Represents the table of the open Revit processes.
/// </summary>
/// <remarks>Any thread can call the members.</remarks>
internal sealed class SessionTable
{
    private readonly Lock _lock = new();
    private readonly SortedDictionary<int, (OpenSession Session, IClientConnector Connector)> _rows = [];

    /// <summary>
    ///     Returns the rows in the order of their process identifiers.
    /// </summary>
    /// <returns>A copy of the rows.</returns>
    public IReadOnlyList<OpenSession> GetSessions()
    {
        lock (_lock)
        {
            return _rows.Values.Select(static row => row.Session).ToArray();
        }
    }

    /// <summary>
    ///     Finds the add-in of a Revit.
    /// </summary>
    /// <param name="processId">The identifier of the Revit process.</param>
    /// <returns>The connector of the add-in, or <see langword="null" /> if the table has no such row.</returns>
    public IClientConnector? FindConnector(int processId)
    {
        lock (_lock)
        {
            return _rows.TryGetValue(processId, out var row) ? row.Connector : null;
        }
    }

    /// <summary>
    ///     Writes the row of a Revit.
    /// </summary>
    /// <param name="session">The new content of the row.</param>
    /// <param name="connector">The connector of the add-in.</param>
    public void Write(OpenSession session, IClientConnector connector)
    {
        lock (_lock)
        {
            _rows[session.ProcessId] = (session, connector);
        }
    }

    /// <summary>
    ///     Deletes the row of a closed connection.
    /// </summary>
    /// <param name="processId">The identifier of the Revit process.</param>
    /// <param name="connector">The connector of the closed connection.</param>
    /// <remarks>If the add-in connected again, the table contains the row of the new connection.</remarks>
    public void Delete(int processId, IClientConnector connector)
    {
        lock (_lock)
        {
            if (_rows.TryGetValue(processId, out var row) && row.Connector == connector)
            {
                _rows.Remove(processId);
            }
        }
    }
}
