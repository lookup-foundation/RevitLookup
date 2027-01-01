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

using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.Inspector.Rows;

/// <summary>
///     Creates the headers of the groups in a list and remembers the collapsed groups.
/// </summary>
/// <param name="step">The step with the list.</param>
internal sealed class RowGroups(InspectorStep step)
{
    private readonly HashSet<string> _collapsedGroups = [];

    /// <summary>
    ///     Creates the rows of a group.
    /// </summary>
    /// <param name="name">The name of the group.</param>
    /// <param name="rows">The content of the group.</param>
    /// <returns>The header and the content, or only the header of a collapsed group. A search expands each group.</returns>
    public IReadOnlyList<InspectorRow> Create(string name, IReadOnlyList<InspectorRow> rows)
    {
        var isExpanded = step.SearchText.Length > 0 || !_collapsedGroups.Contains(name);

        return [new GroupRow(name, rows.Count, RowCountFormat.Find(rows), isExpanded, Toggle), ..isExpanded ? rows : []];
    }

    /// <summary>
    ///     Expands a group.
    /// </summary>
    /// <param name="name">The name of the group.</param>
    public void Expand(string name)
    {
        _collapsedGroups.Remove(name);
    }

    private void Toggle(GroupRow group)
    {
        if (!_collapsedGroups.Remove(group.Name))
        {
            _collapsedGroups.Add(group.Name);
        }

        step.UpdateRows();
    }
}
