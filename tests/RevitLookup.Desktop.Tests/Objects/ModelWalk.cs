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
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Timing;

namespace RevitLookup.Desktop.Tests.Objects;

/// <summary>
///     Opens the objects of the emulated model one from another as a person does it.
/// </summary>
/// <remarks>The walk uses the view models without a window. Its test runs with <see cref="SeparateThreadTestExecutor" />.</remarks>
internal sealed class ModelWalk : IDisposable
{
    private readonly EmulatedAddin _addin;
    private readonly string _foldersPath;
    private readonly IHost _host;
    private readonly IServiceScope _scope;
    private readonly HashSet<string> _visitedTypes = [];

    private ModelWalk(EmulatedAddin addin, IHost host, string foldersPath)
    {
        _addin = addin;
        _host = host;
        _foldersPath = foldersPath;
        _scope = host.Services.CreateScope();
        Inspector = _scope.ServiceProvider.GetRequiredService<InspectorViewModel>();
        ObjectReader = _scope.ServiceProvider.GetRequiredService<ObjectReader>();
        PathReader = new PathReader(ObjectReader, host.Services.GetRequiredService<OpenObjects>(), host.Services.GetRequiredService<RevitSession>(), _scope.ServiceProvider.GetRequiredService<WindowDocument>());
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
    ///     Connects the services of the window process to a new add-in.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the walk before its first object.
    /// </returns>
    public static async Task<ModelWalk> StartAsync(CancellationToken cancellationToken, int revitVersion = 2027)
    {
        var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        var foldersPath = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));

        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult(addin.Connect())));
        builder.Services.RemoveAll<IHostedService>();
        builder.Services.AddSingleton(Options.Create(new ProductFolderOptions { RoamingDataPath = Path.Combine(foldersPath, "Roaming"), LocalDataPath = Path.Combine(foldersPath, "Local") }));
        var host = builder.Build();
        await host.StartAsync(cancellationToken);

        return new ModelWalk(addin, host, foldersPath);
    }

    /// <summary>
    ///     Visits one object of each class that the model contains, and the first items of each collection.
    /// </summary>
    /// <param name="visit">The function that receives the rows of one kind of the open object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task VisitAsync(Func<IReadOnlyList<InspectorRow>, Task> visit, CancellationToken cancellationToken)
    {
        var entryPoints = _addin.Revit.Run(() => GetEntryPoints(_addin.EntryPoints.Root).Where(static entryPoint => entryPoint.Value is not null).DistinctBy(static entryPoint => entryPoint.Value!.GetType()).Select(static entryPoint => entryPoint.Path).ToArray());
        var elements = _addin.Revit.Session.ActiveDocument!.Elements.DistinctBy(static element => element.Object.GetType()).Select(static element => element.Id.ToString(CultureInfo.InvariantCulture));

        foreach (var path in entryPoints.Append("Document").Concat(elements))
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
        // StreamJsonRpc ends the pending requests during its disposal only on a thread without a synchronization context
        Task.Run(_host.Dispose).GetAwaiter().GetResult();
        _addin.Dispose();

        if (Directory.Exists(_foldersPath))
        {
            Directory.Delete(_foldersPath, recursive: true);
        }
    }

    private async Task VisitStepAsync(Func<IReadOnlyList<InspectorRow>, Task> visit, CancellationToken cancellationToken)
    {
        await Polling.WaitUntilAsync(() => Inspector.RequestedPath[^1] is { IsLoading: false } loadedStep && (loadedStep.Rows.Count > 0 || loadedStep.IsEmpty || loadedStep.Failure is not null), cancellationToken);
        var step = Inspector.RequestedPath[^1];

        if (!_visitedTypes.Add($"{(step as MembersStep)?.InspectedObject?.Type} {step.Target.Code?.Type}"))
        {
            return;
        }

        await Polling.WaitUntilAsync(() => Inspector.CurrentStep == step, cancellationToken);
        step.SetVisibleRange(..step.Rows.Count);
        var items = step.Rows.OfType<ItemRow>().Take(2).ToArray();
        var members = step.Rows.OfType<MemberRow>().ToArray();
        await Polling.WaitUntilAsync(() => items.All(item => !item.IsUnread) && members.All(member => !member.IsUnread), cancellationToken);

        foreach (var rows in new IReadOnlyList<InspectorRow>[] { items, members }.Where(rows => rows.Count > 0))
        {
            await visit(rows);
        }

        foreach (var open in items.Select(item => item.OpenCommand).Concat(members.Where(member => member.CanOpen).Select(member => member.OpenCommand)))
        {
            open.Execute(null);
            await Polling.WaitUntilAsync(() => Inspector.RequestedPath[^1] != step, cancellationToken);
            await VisitStepAsync(visit, cancellationToken);
            Inspector.GoTo(step);
        }
    }

    private static IEnumerable<EntryPoint> GetEntryPoints(EntryPoint entryPoint)
    {
        return (entryPoint.GetChildren?.Invoke() ?? []).SelectMany(GetEntryPoints).Prepend(entryPoint);
    }
}
