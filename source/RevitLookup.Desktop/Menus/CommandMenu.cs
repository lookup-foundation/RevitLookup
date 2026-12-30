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

using Avalonia.Controls;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Explorer;

namespace RevitLookup.Desktop.Menus;

/// <summary>
///     Creates the context menus of the rows.
/// </summary>
/// <remarks>A menu contains only the commands that apply to the selected rows.</remarks>
internal static class CommandMenu
{
    /// <summary>
    ///     The longest time between the click and the menu.
    /// </summary>
    /// <remarks>A person perceives a response within <see href="https://web.dev/articles/rail">100 milliseconds</see> as immediate.</remarks>
    private static readonly TimeSpan MaxDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>
    ///     Gets the description of rows without objects.
    /// </summary>
    public static Task<IReadOnlyList<InspectedObject>> NoObjects { get; } = Task.FromResult<IReadOnlyList<InspectedObject>>([]);

    /// <summary>
    ///     Shows a menu.
    /// </summary>
    /// <param name="target">The control with the rows.</param>
    /// <param name="request">The request of the person.</param>
    /// <param name="description">The reading of the objects in the selected rows.</param>
    /// <param name="createGroups">The function that creates the commands for the objects.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     If Revit doesn't return the objects in time, the menu opens without their commands and receives them later.
    ///     If the reading fails, the menu opens without their commands. The returned task then fails with the exception of the reading.
    /// </remarks>
    public static async Task ShowAsync(Control target, ContextRequestedEventArgs request, Task<IReadOnlyList<InspectedObject>> description, Func<IReadOnlyList<InspectedObject>, IEnumerable<IReadOnlyList<Control>>> createGroups)
    {
        // The position is known only during the event
        var isPointer = request.TryGetPosition(target, out _);
        var placementTarget = isPointer ? target : request.Source as Control ?? target;
        var menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft };

        await Task.WhenAny(description, Task.Delay(MaxDelay));
        var hasObjects = description.IsCompletedSuccessfully;
        ShowItems(menu, createGroups(hasObjects ? description.Result : []));

        if (menu.Items.Count > 0)
        {
            menu.ShowAt(placementTarget, isPointer);
        }

        if (await description is { Count: > 0 } objects && !hasObjects && menu.IsOpen)
        {
            ShowItems(menu, createGroups(objects));
        }
    }

    /// <summary>
    ///     Creates an item of a menu.
    /// </summary>
    /// <param name="header">The name of the command.</param>
    /// <param name="gesture">The keys of the command, or <see langword="null" /> if it has none.</param>
    /// <param name="execute">The command.</param>
    /// <param name="symbol">The icon that the command also has on a button of the window, or <see langword="null" />.</param>
    /// <returns>The item.</returns>
    public static MenuItem CreateItem(string header, KeyGesture? gesture, Action execute, Symbol? symbol = null)
    {
        var item = new MenuItem { Header = header, InputGesture = gesture, Icon = symbol is { } icon ? new SymbolIcon { Symbol = icon } : null };
        item.Click += (_, _) => execute();

        return item;
    }

    /// <summary>
    ///     Creates an item of a menu for a command with keys.
    /// </summary>
    /// <param name="command">The name, the keys, and the icon.</param>
    /// <param name="execute">The command.</param>
    /// <returns>The item.</returns>
    public static MenuItem CreateItem(MenuCommand command, Action execute)
    {
        return CreateItem(command.Name, command.Gesture, execute, command.Icon);
    }

    /// <summary>
    ///     Creates the commands of objects.
    /// </summary>
    /// <param name="objects">The objects.</param>
    /// <param name="runAction">The function that runs a command of the descriptor. Only a single object has these commands.</param>
    /// <param name="selectInRevit">The function that selects the elements in Revit.</param>
    /// <param name="showInRevit">The function that zooms the view of Revit to the elements.</param>
    /// <param name="delete">The function that deletes the elements after a confirmation.</param>
    /// <returns>The items.</returns>
    public static IReadOnlyList<Control> CreateObjectItems(IReadOnlyList<InspectedObject> objects, Action<InspectedObject, ObjectAction> runAction, Action selectInRevit, Action showInRevit, Action delete)
    {
        var items = new List<Control>();

        if (objects is [var inspectedObject])
        {
            foreach (var action in inspectedObject.Actions.Where(action => action is { Shortcut: null, ChangesModel: false }))
            {
                var item = CreateItem(action.Name, gesture: null, () => runAction(inspectedObject, action));
                item.IsEnabled = action.CanExecute;
                items.Add(item);
            }
        }

        if (objects.Any(static item => item.IsSelectable))
        {
            items.Add(CreateItem(MenuCommand.SelectInRevit, selectInRevit));
            items.Add(CreateItem(MenuCommand.ZoomToSelection, showInRevit));
        }

        if (objects.Any(static item => item.Element is not null))
        {
            var item = CreateItem(MenuCommand.Delete, delete);
            item.IsEnabled = objects.Any(static item => item.IsDeletable);
            items.Add(item);
        }

        return items;
    }

    /// <summary>
    ///     Creates the commands that copy the rows.
    /// </summary>
    /// <param name="options">The texts of the rows.</param>
    /// <param name="copy">The function that copies a text.</param>
    /// <returns>The items.</returns>
    public static IReadOnlyList<Control> CreateCopyItems(CopyOptions options, Action<CopyFormat> copy)
    {
        var copyItem = new MenuItem { Header = "Copy", Icon = new SymbolIcon { Symbol = Symbol.Copy } };

        foreach (var item in JoinGroups([
                     CreateCopyItems(options, copy, [CopyFormat.MemberName, CopyFormat.NameAndValue, CopyFormat.Path, CopyFormat.Command, CopyFormat.Code]),
                     CreateCopyItems(options, copy, [CopyFormat.Id, CopyFormat.ObjectName, CopyFormat.Json])
                 ]))
        {
            copyItem.Items.Add(item);
        }

        return [..CreateCopyItems(options, copy, [CopyFormat.Value]), ..copyItem.Items.Count > 0 ? [copyItem] : Array.Empty<Control>()];
    }

    /// <summary>
    ///     Creates the command that opens the documentation.
    /// </summary>
    /// <param name="address">The address of the page, or <see langword="null" /> if the documentation has none.</param>
    /// <param name="open">The function that opens the page.</param>
    /// <returns>The items.</returns>
    public static IReadOnlyList<Control> CreateDocumentationItems(Uri? address, Action<Uri> open)
    {
        return address is null ? [] : [CreateItem(MenuCommand.ExternalDocumentation, () => open(address))];
    }

    private static IReadOnlyList<Control> CreateCopyItems(CopyOptions options, Action<CopyFormat> copy, IEnumerable<CopyFormat> formats)
    {
        return [..formats.Where(options.Formats.Contains).Select(format => CreateItem(GetHeader(format, options), format == options.MainFormat ? new KeyGesture(Key.C, KeyModifiers.Control) : null, () => copy(format)))];
    }

    private static string GetHeader(CopyFormat format, CopyOptions options)
    {
        var hasOneRow = options.RowCount == 1;
        var hasOneObject = options.ObjectCount == 1;

        return format switch
        {
            CopyFormat.Value => hasOneRow ? "Copy Value" : "Copy Values",
            CopyFormat.MemberName => hasOneRow ? "Member Name" : "Member Names",
            CopyFormat.NameAndValue => hasOneRow ? "Name and Value" : "Names and Values",
            CopyFormat.Path => hasOneRow ? "Path" : "Paths",
            CopyFormat.Command => "Terminal Command",
            CopyFormat.Code => hasOneRow ? "C# Expression" : "C# Expressions",
            CopyFormat.Id => hasOneObject ? "ID" : "IDs",
            CopyFormat.ObjectName => hasOneObject ? "Object Name" : "Object Names",
            CopyFormat.Json => "JSON",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, message: null)
        };
    }

    private static void ShowItems(MenuFlyout menu, IEnumerable<IReadOnlyList<Control>> groups)
    {
        menu.Items.Clear();

        foreach (var item in JoinGroups(groups))
        {
            menu.Items.Add(item);
        }
    }

    private static IEnumerable<Control> JoinGroups(IEnumerable<IReadOnlyList<Control>> groups)
    {
        return groups.Where(group => group.Count > 0).SelectMany((group, index) => index == 0 ? group : group.Prepend(new Separator()));
    }
}
