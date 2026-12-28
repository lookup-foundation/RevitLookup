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
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Tests.Copying;

/// <summary>
///     Opens the objects of the emulated model one from another as a person does it.
/// </summary>
internal sealed class ModelWalk : IDisposable
{
    private readonly ConnectedDesktop _desktop;
    private readonly IServiceScope _scope;
    private readonly HashSet<string> _visitedTypes = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelWalk" /> class.
    /// </summary>
    /// <param name="desktop">The window process with the emulated Revit.</param>
    public ModelWalk(ConnectedDesktop desktop)
    {
        _desktop = desktop;
        _scope = desktop.GetService<IServiceScopeFactory>().CreateScope();
        Inspector = _scope.ServiceProvider.GetRequiredService<InspectorViewModel>();
        ObjectReader = _scope.ServiceProvider.GetRequiredService<ObjectReader>();
        PathReader = new PathReader(ObjectReader, desktop.GetService<OpenObjects>(), desktop.GetService<RevitSession>());
    }

    /// <summary>
    ///     Gets the open object.
    /// </summary>
    public InspectorViewModel Inspector { get; }

    /// <summary>
    ///     Gets the requests to Revit.
    /// </summary>
    public ObjectReader ObjectReader { get; }

    /// <summary>
    ///     Gets the reader of the copied paths.
    /// </summary>
    public PathReader PathReader { get; }

    /// <summary>
    ///     Visits one object of each class that the model contains, and the first items of each collection.
    /// </summary>
    /// <param name="visit">The function that receives the rows of one kind of the open object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task VisitAsync(Func<IReadOnlyList<InspectorRow>, Task> visit, CancellationToken cancellationToken)
    {
        var session = _desktop.Addin.Revit.Session;
        var roots = session.Roots.DistinctBy(root => root.Type).Select(root => root.Key!);
        var elements = session.Document!.Elements.DistinctBy(element => element.Type).Select(element => element.Id.ToString(CultureInfo.InvariantCulture));

        foreach (var path in roots.Append("Document").Concat(elements))
        {
            var start = await ObjectReader.OpenAsync(path, documentId: null, cancellationToken);
            Inspector.Open([start.ObjectId]);
            await VisitStepAsync(visit, cancellationToken);
        }
    }

    /// <summary>
    ///     Copies a text of rows.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="rows">The rows of one kind.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the lines.
    /// </returns>
    public async Task<IReadOnlyList<string>> CopyAsync(CopyFormat format, params IReadOnlyList<InspectorRow> rows)
    {
        Inspector.CurrentStep!.Select(rows, rows[0]);
        var text = await Inspector.CreateCopyTextAsync(format);

        return text!.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _scope.Dispose();
    }

    private async Task VisitStepAsync(Func<IReadOnlyList<InspectorRow>, Task> visit, CancellationToken cancellationToken)
    {
        var step = Inspector.RequestedPath[^1];
        await ConnectedDesktop.WaitAsync(() => !step.IsLoading && (step.Rows.Count > 0 || step.IsEmpty || step.Failure is not null), cancellationToken);

        if (!_visitedTypes.Add($"{(step as MembersStep)?.InspectedObject?.Type} {step.Target.Code?.Type}"))
        {
            return;
        }

        await ConnectedDesktop.WaitAsync(() => Inspector.CurrentStep == step, cancellationToken);
        step.SetVisibleRange(..step.Rows.Count);
        var items = step.Rows.OfType<ItemRow>().Take(2).ToArray();
        var members = step.Rows.OfType<MemberRow>().ToArray();
        await ConnectedDesktop.WaitAsync(() => items.All(item => !item.IsUnread) && members.All(member => !member.IsUnread), cancellationToken);

        foreach (var rows in new IReadOnlyList<InspectorRow>[] { items, members }.Where(rows => rows.Count > 0))
        {
            await visit(rows);
        }

        foreach (var open in items.Select(item => item.OpenCommand).Concat(members.Where(member => member.CanOpen).Select(member => member.OpenCommand)))
        {
            open.Execute(null);
            await ConnectedDesktop.WaitAsync(() => Inspector.RequestedPath[^1] != step, cancellationToken);
            await VisitStepAsync(visit, cancellationToken);
            Inspector.GoTo(step);
        }
    }
}
