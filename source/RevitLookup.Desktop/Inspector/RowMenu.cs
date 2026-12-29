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
using Avalonia.Controls;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Creates the commands of the selected rows in the list.
/// </summary>
/// <param name="inspector">The open object.</param>
/// <param name="step">The step with the rows.</param>
/// <param name="copy">The function that copies a text of the rows.</param>
/// <param name="openPage">The function that opens a page of the documentation.</param>
internal sealed class RowMenu(InspectorViewModel inspector, InspectorStep step, Action<CopyFormat> copy, Action<Uri> openPage)
{
    /// <summary>
    ///     Gets the value under the pointer, or <see langword="null" /> outside the values of a table.
    /// </summary>
    public ValueCell? Cell { get; init; }

    /// <summary>
    ///     Creates the groups of the commands.
    /// </summary>
    /// <param name="objects">The objects in the selected rows.</param>
    /// <returns>The items of each group in the order of the menu.</returns>
    public IEnumerable<IReadOnlyList<Control>> CreateGroups(IReadOnlyList<InspectedObject> objects)
    {
        var row = step.SelectedRows.Count == 1 ? step.SelectedRow : null;

        return
        [
            row switch
            {
                MemberRow member => CreateMemberItems(member),
                ComparedRow member => [..member.CanOpen ? CreateOpenItems("Open Value", () => member.OpenCommand.Execute(null), member.OpenInNewWindow) : [], ..CreateEditItems(member, member.CanEdit)],
                _ when step is ComparisonStep { Layout: ComparisonLayout.Table } table => CreateTableItems(table, row as ItemRow),
                ItemRow { CanOpen: true } item => CreateOpenItems("Open Value", () => item.OpenCommand.Execute(null), item.OpenInNewWindow),
                _ => []
            },
            CommandMenu.CreateObjectItems(objects, (inspectedObject, action) => inspector.RunActionCommand.Execute(new ObjectCommand(inspectedObject.ObjectId, action)), () => inspector.SelectInRevitCommand.Execute(null), () => inspector.ShowInRevitCommand.Execute(null), () => inspector.DeleteCommand.Execute(null)),
            [
                ..row is DeclaredRow pinnedMember ? [CommandMenu.CreateItem(pinnedMember.IsPinned ? "Unpin" : "Pin to Top", gesture: null, () => pinnedMember.TogglePinCommand.Execute(null), pinnedMember.IsPinned ? Symbol.PinOff : Symbol.Pin)] : Array.Empty<Control>(),
                CommandMenu.CreateItem("Refresh", new KeyGesture(Key.F5), () => inspector.RefreshCommand.Execute(null), Symbol.ArrowClockwise)
            ],
            CommandMenu.CreateCopyItems(step.GetCopyOptions(objects), copy),
            CommandMenu.CreateDocumentationItems(row is null ? null : inspector.FindDocumentation(), openPage)
        ];
    }

    private IReadOnlyList<Control> CreateTableItems(ComparisonStep table, ItemRow? row)
    {
        var items = new List<Control>();
        var value = Cell?.Value;

        if (row is null)
        {
            items.Add(CommandMenu.CreateItem(string.Create(CultureInfo.InvariantCulture, $"Compare {table.SelectedRows.Count:N0} Objects"), gesture: null, () => table.OpenSelection(isNewWindow: false)));
            items.Add(CommandMenu.CreateItem("Open in New Window", gesture: null, () => table.OpenSelection(isNewWindow: true), Symbol.WindowNew));
        }
        else if (value is { CanOpen: true })
        {
            items.AddRange(CreateOpenItems("Open Value", () => table.OpenValue(row, Cell!.Member, isNewWindow: false), () => table.OpenValue(row, Cell!.Member, isNewWindow: true)));
            items.Insert(0, CommandMenu.CreateItem("Open Object", gesture: null, () => row.OpenCommand.Execute(null)));
        }
        else if (row.CanOpen)
        {
            items.AddRange(CreateOpenItems("Open Object", () => row.OpenCommand.Execute(null), row.OpenInNewWindow));
        }

        if (Cell is not null)
        {
            items.AddRange(CreateEditItems(Cell.Member, value is { Member.HasEditedText: true }));
        }

        if (value is not null && Cell!.Member.Values.IsDifferent)
        {
            items.Add(CommandMenu.CreateItem("Keep Only This Value", gesture: null, () => table.FilterByValue(Cell.Member, value)));
        }

        return items;
    }

    private IReadOnlyList<Control> CreateMemberItems(MemberRow member)
    {
        var items = new List<Control>();

        if (member.CanOpen)
        {
            items.AddRange(CreateOpenItems("Open Value", () => member.OpenCommand.Execute(null), member.OpenInNewWindow));
        }

        if (member.IsParameter)
        {
            items.AddRange(member.CanOpen ? [CommandMenu.CreateItem("Open Parameter", gesture: null, () => member.OpenParameter(isNewWindow: false))] : CreateOpenItems("Open Parameter", () => member.OpenParameter(isNewWindow: false), () => member.OpenParameter(isNewWindow: true)));
        }

        if (member.CanRepeat)
        {
            var isEvaluated = member is { CanEvaluate: false, RequiresArguments: false };
            items.Add(CommandMenu.CreateItem(isEvaluated ? "Evaluate Again" : "Evaluate", new KeyGesture(isEvaluated ? Key.F8 : Key.Enter), () => member.EvaluateCommand.Execute(null), Symbol.Play));
        }

        if (member is { CanRepeat: true, Declaration.Kind: MemberKind.Method } or { CanRepeat: true, Member.State: MemberState.Failed })
        {
            items.Add(CommandMenu.CreateItem("Evaluate in a Transaction", new KeyGesture(Key.F8, KeyModifiers.Alt), member.EvaluateInTransaction));
        }

        items.AddRange(CreateEditItems(member, member.CanEdit));

        return items;
    }

    private IEnumerable<Control> CreateEditItems(DeclaredRow member, bool canEdit)
    {
        if (canEdit)
        {
            yield return CommandMenu.CreateItem("Edit", new KeyGesture(Key.F2), () => inspector.EditValueCommand.Execute(member), Symbol.Edit);
        }

        if (member.CanRestore)
        {
            yield return CommandMenu.CreateItem("Restore Value", gesture: null, () => inspector.RestoreValueCommand.Execute(member));
        }
    }

    private static IReadOnlyList<Control> CreateOpenItems(string header, Action open, Action openInNewWindow)
    {
        return
        [
            CommandMenu.CreateItem(header, new KeyGesture(Key.Enter), open),
            CommandMenu.CreateItem("Open in New Window", new KeyGesture(Key.Enter, KeyModifiers.Shift), openInNewWindow, Symbol.WindowNew)
        ];
    }
}
