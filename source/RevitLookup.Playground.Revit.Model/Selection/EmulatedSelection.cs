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

using Microsoft.Extensions.Hosting;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Selection;

/// <summary>
///     Represents the actions of a person in the views of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the documents.</param>
internal sealed class EmulatedSelection(EmulatedRevit revit) : IHostedService
{
    private volatile PendingPick? _pick;

    /// <summary>
    ///     An event that is raised after a change of the selection.
    /// </summary>
    public event EventHandler<SampleDocument>? Changed
    {
        add => revit.Session.SelectionChanged += value;
        remove => revit.Session.SelectionChanged -= value;
    }

    /// <summary>
    ///     An event that is raised when a client starts a pick and when the pick ends.
    /// </summary>
    public event EventHandler? PickChanged;

    /// <summary>
    ///     Gets the kind of the object that Revit asks for, or <see langword="null" /> if no pick is active.
    /// </summary>
    public PickKind? ActivePickKind => _pick?.Kind;

    /// <summary>
    ///     Gets the selected elements of the active document.
    /// </summary>
    public IReadOnlyList<SampleElement> SelectedElements => revit.Run(() => (revit.Session.ActiveDocument?.Selection ?? []).Where(static reference => reference.m_proxy.Geometry is null).Select(static reference => reference.m_proxy.Element).ToArray());

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        revit.StateChanged += OnRevitStateChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>The method cancels the active pick.</remarks>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        CompletePick(isCanceled: true);
        revit.StateChanged -= OnRevitStateChanged;

        return Task.CompletedTask;
    }

    /// <summary>
    ///     Selects elements as a person does in a view of Revit.
    /// </summary>
    /// <param name="elements">The elements of the active document.</param>
    public void Select(IEnumerable<SampleElement> elements)
    {
        revit.Run(() =>
        {
            revit.Session.Select(revit.Session.ActiveDocument!, [.. elements.Select(static element => new Reference(element.Object))]);

            return revit;
        });
    }

    /// <summary>
    ///     Ends the active pick.
    /// </summary>
    /// <param name="isCanceled"><see langword="true" /> to cancel the pick; otherwise, <see langword="false" /> to pick an object of the requested kind.</param>
    public void CompletePick(bool isCanceled)
    {
        if (_pick is { } pick)
        {
            EndPick(pick, isCanceled ? null : revit.Run(() => FindObject(pick.Kind)));
        }
    }

    /// <summary>
    ///     Asks the person for an object and waits until the pick ends.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The reference to the picked object, or <see langword="null" /> if the person canceled the pick.</returns>
    /// <remarks>Only a function that <see cref="EmulatedRevit.Run{TResult}" /> or <see cref="EmulatedRevit.TryRun" /> runs can call the method.</remarks>
    public Reference? Pick(PickKind kind)
    {
        var pick = new PendingPick(kind, new TaskCompletionSource<Reference?>());
        _pick = pick;
        revit.IsCommandActive = true;
        PickChanged?.Invoke(this, EventArgs.Empty);

        return revit.WaitForPerson(pick.Completion.Task);
    }

    private void OnRevitStateChanged(object? sender, EventArgs eventArgs)
    {
        if (_pick is { } pick && !revit.IsCommandActive)
        {
            EndPick(pick, pickedObject: null);
        }
    }

    private void EndPick(PendingPick pick, Reference? pickedObject)
    {
        if (Interlocked.CompareExchange(ref _pick, null, pick) == pick)
        {
            revit.IsCommandActive = false;
            pick.Completion.SetResult(pickedObject);
            PickChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Finds the first object of a kind.
    /// </summary>
    private Reference? FindObject(PickKind kind)
    {
        if (revit.Session.ActiveDocument is not { } document || document.GetElements("Walls") is not [var wall, ..])
        {
            return null;
        }

        var solid = wall.Object[new Options()]!.OfType<Solid>().First();

        return kind switch
        {
            PickKind.Face => solid.Faces.Cast<Face>().First().Reference,
            PickKind.Edge => solid.Edges.Cast<Edge>().First().Reference,
            PickKind.Point => new Reference(wall, geometry: null, link: null, ((LocationCurve)wall.Object.Location!).Curve.GetEndPoint(0)),
            PickKind.SubElement => new Reference((document.GetOpenings(wall).FirstOrDefault() ?? wall).Object),
            PickKind.LinkedElement when document.GetElements("RVT Links") is [var link, ..] => new Reference(document.GetLinkedDocument(link).Walls[0], geometry: null, link),
            _ => null
        };
    }

    private sealed record PendingPick(PickKind Kind, TaskCompletionSource<Reference?> Completion);
}
