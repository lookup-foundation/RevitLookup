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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Represents an object of a collection with its name and its description.
/// </summary>
internal sealed partial class ItemRow : InspectorRow
{
    private readonly Action<ItemRow, bool> _open;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemRow" /> class.
    /// </summary>
    /// <param name="index">The position of the object in the collection.</param>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="content">The content that the row shows until the reading, or <see langword="null" />.</param>
    /// <param name="open">A function that opens the object. The second argument is <see langword="true" /> for a new window.</param>
    public ItemRow(int index, string objectId, ItemContent? content, Action<ItemRow, bool> open)
    {
        _open = open;
        Index = index;
        ObjectId = objectId;
        Content = content;
        IsPending = content is null;
        IsUnread = true;
    }

    /// <summary>
    ///     Gets the position of the object in the collection.
    /// </summary>
    public int Index { get; }

    /// <summary>
    ///     Gets the identifier of the object.
    /// </summary>
    public string ObjectId { get; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the object is a variant: the value of a member for one of several arguments.
    /// </summary>
    public bool IsVariant { get; init; }

    /// <inheritdoc />
    public override string Name => Content?.Name ?? string.Empty;

    /// <summary>
    ///     Gets the object, or <see langword="null" /> if Revit hasn't returned it.
    /// </summary>
    public InspectedObject? Item { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether Revit hasn't returned the object.
    /// </summary>
    [ObservableProperty]
    public partial bool IsPending { get; private set; }

    /// <summary>
    ///     Gets the name and the description, or <see langword="null" /> if Revit didn't read the object.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name), nameof(CanOpen))]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    public partial ItemContent? Content { get; private set; }

    /// <summary>
    ///     Gets the reason why the last reading returned no object, or <see langword="null" />.
    /// </summary>
    public InspectorFailure? Failure => IsUnread ? null : Content?.Failure;

    /// <summary>
    ///     Gets a value indicating whether the object opens.
    /// </summary>
    public bool CanOpen => Content is { Failure: null };

    /// <summary>
    ///     Gets a value indicating whether the row shows the previous quantity until the next reading.
    /// </summary>
    public bool HasOutdatedQuantity => IsUnread && Item?.Quantity is not null;

    /// <inheritdoc />
    protected override IEnumerable<string?> ValueTexts => [Content?.Description];

    /// <inheritdoc />
    protected override IEnumerable<string?> HiddenTexts => [Item?.Quantity?.CompleteText];

    /// <summary>
    ///     Creates the path that opens the object again.
    /// </summary>
    /// <param name="collectionPath">The path of the collection, or <see langword="null" /> if Revit doesn't find the collection by a path.</param>
    /// <returns>The path, or <see langword="null" /> if the collection has none.</returns>
    public string? GetPath(string? collectionPath)
    {
        return collectionPath is null ? null : Item?.Path ?? string.Create(CultureInfo.InvariantCulture, $"{collectionPath}[{Index}]");
    }

    /// <summary>
    ///     Shows the object after a reading.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <param name="decimalDigitCount">The number of digits after the point in the quantity, or <see langword="null" /> for all digits.</param>
    public void Show(InspectedObject item, int? decimalDigitCount)
    {
        Item = item;
        Show(CreateContent(item, decimalDigitCount));
    }

    /// <summary>
    ///     Shows why Revit returned no object.
    /// </summary>
    /// <param name="failure">The reason.</param>
    public void Show(InspectorFailure failure)
    {
        Item = null;
        Show(new ItemContent { Name = Name, Failure = failure });
    }

    /// <summary>
    ///     Marks the content as unread.
    /// </summary>
    public void MarkUnread()
    {
        IsUnread = true;
        IsPending = Content is null;
    }

    /// <summary>
    ///     Marks a quantity as unread after a change of the units.
    /// </summary>
    public void MarkQuantityUnread()
    {
        IsUnread |= Item?.Quantity is not null;
    }

    /// <summary>
    ///     Shows the quantity with the digits that the settings select.
    /// </summary>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    public void UpdateNumbers(int? decimalDigitCount)
    {
        if (Item is { Quantity: not null } item)
        {
            Content = CreateContent(item, decimalDigitCount);
        }
    }

    /// <summary>
    ///     Opens the object in a new window.
    /// </summary>
    public void OpenInNewWindow()
    {
        _open(this, true);
    }

    private static ItemContent CreateContent(InspectedObject item, int? decimalDigitCount)
    {
        return new ItemContent { Name = item.Name, Description = item.Description is { } description ? NumberText.RoundEnd(item.Quantity, description, decimalDigitCount) : null };
    }

    private void Show(ItemContent content)
    {
        Content = content;
        IsPending = false;
        IsUnread = false;
    }

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open()
    {
        _open(this, false);
    }
}
