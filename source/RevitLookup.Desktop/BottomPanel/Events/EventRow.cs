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

using System.Collections;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.BottomPanel.Events;

/// <summary>
///     Represents an event of Revit, or several equal events one after another.
/// </summary>
internal sealed partial class EventRow : InspectorRow
{
    private readonly EventName _name;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventRow" /> class.
    /// </summary>
    /// <param name="revitEvent">The event.</param>
    /// <param name="arguments">The members of its arguments.</param>
    public EventRow(RecordedEvent revitEvent, EventArgumentsMembers arguments)
    {
        _name = new EventName(revitEvent.Name);
        Event = revitEvent;
        Arguments = arguments;
        Members = arguments.Members;
        IsUnread = HasMembers;

        if (arguments.Failure is { } reason)
        {
            ShowFailure(reason);
        }
    }

    /// <summary>
    ///     Gets the comparer of the times.
    /// </summary>
    public static IComparer TimeComparer { get; } = Comparer<EventRow>.Create(static (left, right) => left.Event.RaisedAt.CompareTo(right.Event.RaisedAt));

    /// <summary>
    ///     Gets the comparer of the names. The newest of the events with the same name is the first one.
    /// </summary>
    public static IComparer NameComparer { get; } = CreateComparer(static row => row.Name);

    /// <summary>
    ///     Gets the comparer of the callers. The newest of the events with the same caller is the first one.
    /// </summary>
    public static IComparer CallerComparer { get; } = CreateComparer(static row => row.Caller);

    /// <inheritdoc />
    public override string Name => _name.Name;

    /// <summary>
    ///     Gets the last one of the equal events.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Time))]
    public partial RecordedEvent Event { get; private set; }

    /// <summary>
    ///     Gets the number of the equal events.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    public partial int Count { get; private set; } = 1;

    /// <summary>
    ///     Gets the text that describes the arguments.
    /// </summary>
    [ObservableProperty]
    public partial string Text { get; private set; } = string.Empty;

    /// <summary>
    ///     Gets a value indicating whether an add-in canceled the operation.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    public partial bool IsCanceled { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the operation failed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    public partial bool HasFailed { get; private set; }

    /// <summary>
    ///     Gets the members of the arguments with their values.
    /// </summary>
    /// <remarks>Until Revit returns the values, the members have the state <see cref="MemberState.Pending" />.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<InspectedMember> Members { get; private set; }

    /// <summary>
    ///     Gets the reason why Revit can't return the arguments, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? Failure { get; private set; }

    /// <summary>
    ///     Gets the declarations of the arguments.
    /// </summary>
    public EventArgumentsMembers Arguments { get; }

    /// <summary>
    ///     Gets a value indicating whether the arguments describe the event.
    /// </summary>
    public bool HasMembers => Arguments.Members.Count > 0;

    /// <summary>
    ///     Gets the local time of the event.
    /// </summary>
    public string Time => Event.RaisedAt.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);

    /// <summary>
    ///     Gets the text for the number of the equal events, or <see langword="null" /> for a single one.
    /// </summary>
    public string? CountText => Count > 1 ? string.Create(CultureInfo.InvariantCulture, $"×{Count:N0}") : null;

    /// <summary>
    ///     Gets the method of the add-in that caused the event, or the name of Revit.
    /// </summary>
    public string Caller => Event.CalledFrom ?? "Revit";

    /// <summary>
    ///     Gets the name, the class of the arguments if it is known, the class that raised the event, and the result of the operation.
    /// </summary>
    public string Description => $"{Name}{(Arguments.ClassName is { } className ? $": {className}" : string.Empty)}, raised by {_name.Sender}{(IsCanceled ? ", canceled" : HasFailed ? ", failed" : string.Empty)}";

    /// <summary>
    ///     Gets the arguments that open as an object.
    /// </summary>
    public ObjectTarget Target => new() { ObjectId = Event.ObjectId, Name = Name };

    /// <summary>
    ///     Gets a value indicating whether the recorder removed the event.
    /// </summary>
    public bool IsRemoved { get; private set; }

    /// <summary>
    ///     Adds an equal event to the row.
    /// </summary>
    /// <param name="revitEvent">The event.</param>
    /// <returns><see langword="true" /> if the row contains the event; <see langword="false" /> if the event is different.</returns>
    public bool TryRepeat(RecordedEvent revitEvent)
    {
        if (HasMembers || Failure is not null || revitEvent.Name != Event.Name || revitEvent.CalledFrom != Event.CalledFrom)
        {
            return false;
        }

        Event = revitEvent;
        Count++;

        return true;
    }

    /// <summary>
    ///     Shows the arguments that Revit returned.
    /// </summary>
    /// <param name="description">The description of the arguments, or <see langword="null" />.</param>
    /// <param name="values">The members at the paths of <see cref="EventArgumentsMembers.Paths" />.</param>
    /// <param name="documentName">The name of the document that the window shows, or <see langword="null" />. The text excludes this name.</param>
    public void Show(string? description, IReadOnlyList<InspectedMember> values, string? documentName)
    {
        var status = values.FirstOrDefault(member => member.Name is "Status")?.Value as EnumValue;

        IsCanceled = status?.Name is "Cancelled" || values.Any(member => member is { Name: EventArgumentsMembers.CancellationMember, Value: BooleanValue { Value: true } });
        HasFailed = status?.Name is "Failed";
        Members = values.Take(Arguments.Members.Count).ToArray();
        Text = description ?? string.Join(", ", Members.Where(member => member.DeclaringType == Arguments.ClassName).Select(member => (member.Name, Text: GetText(member.Value))).Where(member => member.Text is { Length: > 0 } && member.Text != documentName).Select(member => $"{member.Name}: {member.Text}"));
        IsUnread = false;
    }

    /// <summary>
    ///     Shows why Revit can't return the arguments.
    /// </summary>
    /// <param name="reason">The reason.</param>
    public void ShowFailure(string reason)
    {
        Members = [];
        Failure = reason;
        Text = reason;
        IsUnread = false;
    }

    /// <summary>
    ///     Marks the event as removed.
    /// </summary>
    /// <returns>The identifiers of the arguments and their values.</returns>
    public IEnumerable<string> Remove()
    {
        IsRemoved = true;
        IsUnread = false;

        return [Event.ObjectId, .. Members.Select(member => member.Value?.ObjectId).OfType<string>()];
    }

    private static Comparer<EventRow> CreateComparer(Func<EventRow, string> select)
    {
        return Comparer<EventRow>.Create((left, right) => StringComparer.OrdinalIgnoreCase.Compare(select(left), select(right)) is var result and not 0 ? result : right.Event.RaisedAt.CompareTo(left.Event.RaisedAt));
    }

    private static string? GetText(InspectedValue? value)
    {
        return value switch
        {
            null or NullValue or VoidValue or InvalidElementIdValue or CollectionValue { ItemCount: 0 } => null,
            CollectionValue { ItemCount: 1, FirstItems: [var item] } => item,
            _ => value.Text
        };
    }
}
