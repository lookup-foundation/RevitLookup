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

using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Objects;

/// <summary>
///     Writes the values of members.
/// </summary>
/// <param name="editing">The contract that changes the model.</param>
/// <param name="objectReader">The reader of the changed values in the units of the settings.</param>
/// <param name="requests">The requests that wait for the end of a dialog or a command in Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="generalSettings">The settings with the units of the values.</param>
internal sealed class MemberWriter(IEditing editing, ObjectReader objectReader, RevitRequests requests, OpenObjects openObjects, SettingsFile<GeneralSettings> generalSettings)
{
    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged
    {
        add
        {
            requests.IsWaitingChanged += value;
            objectReader.IsWaitingChanged += value;
        }
        remove
        {
            requests.IsWaitingChanged -= value;
            objectReader.IsWaitingChanged -= value;
        }
    }

    /// <summary>
    ///     Gets a value indicating whether a change waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => requests.IsWaiting || objectReader.IsWaiting;

    /// <summary>
    ///     Writes new values of one member in one transaction.
    /// </summary>
    /// <param name="changes">The values of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous writing.
    ///     The task result contains the member of each object after the transaction.
    /// </returns>
    /// <remarks>If Revit rejects one value, the model has all previous values.</remarks>
    public async Task<IReadOnlyList<InspectedMembers>> WriteAsync(IReadOnlyList<MemberChange> changes, CancellationToken cancellationToken)
    {
        var request = new WriteMembersRequest { Changes = changes, MaxItemCount = ObjectReader.MaxItemCount, MaxTextLength = ObjectReader.MaxTextLength };
        var result = await requests.SendAsync(token => editing.WriteAsync(request, token), cancellationToken);
        openObjects.Add(result.Objects.SelectMany(item => item.Members).Select(member => member.Value?.ObjectId).OfType<string>().ToArray());

        return generalSettings.Current.UnitSystem is not QuantityUnitSystem.Project && result.Objects.Any(item => item.Members.Any(member => member.Value is QuantityValue))
            ? await objectReader.ReadQuantitiesAsync([..changes.Select(change => change.ObjectId)], changes[0].MemberPath, CancellationToken.None)
            : result.Objects;
    }
}
