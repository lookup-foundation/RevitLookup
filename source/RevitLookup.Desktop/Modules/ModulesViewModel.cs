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
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Modules;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Modules;

/// <summary>
///     Represents the section with the loaded assemblies.
/// </summary>
internal sealed partial class ModulesViewModel : SectionViewModel
{
    private const int FirstVersionWithLoadContexts = 2025;

    private readonly IModules _contract;
    private readonly ILogger<ModulesViewModel> _logger;
    private IReadOnlyList<ModuleRow> _modules = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModulesViewModel" /> class.
    /// </summary>
    /// <param name="contract">The contract that reads the assemblies.</param>
    /// <param name="session">The session with the version of Revit.</param>
    /// <param name="logger">The logger of the failures.</param>
    public ModulesViewModel(IModules contract, RevitSession session, ILogger<ModulesViewModel> logger) : base(Section.Modules)
    {
        _contract = contract;
        _logger = logger;

        HasLoadContexts = int.Parse(session.RevitVersion, CultureInfo.InvariantCulture) >= FirstVersionWithLoadContexts;
        LoadContextFilters = [CreateFilterOfAll()];
        SelectedFilter = LoadContextFilters[0];
    }

    /// <summary>
    ///     Gets a value indicating whether Revit isolates its add-ins in load contexts. An earlier version loads every assembly into one application domain.
    /// </summary>
    public bool HasLoadContexts { get; }

    /// <summary>
    ///     Gets the name of the place that contains an assembly.
    /// </summary>
    public string LoadContextHeader => HasLoadContexts ? "Load context" : "Domain";

    /// <summary>
    ///     Gets the header of the assemblies with the name of the selected one.
    /// </summary>
    public string CopiesHeader => HasLoadContexts ? "In other load contexts" : "Other copies in the domain";

    /// <summary>
    ///     Gets or sets the text of the search.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets the load contexts with the number of their assemblies.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<LoadContextFilter> LoadContextFilters { get; private set; }

    /// <summary>
    ///     Gets or sets the visible load context.
    /// </summary>
    [ObservableProperty]
    public partial LoadContextFilter? SelectedFilter { get; set; }

    /// <summary>
    ///     Gets the visible assemblies.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<ModuleRow> Rows { get; private set; } = [];

    /// <summary>
    ///     Gets the message of the last failed reading, or <see langword="null" /> after a successful one.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets or sets the assembly in the panel of details.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Values), nameof(Copies))]
    public partial ModuleRow? SelectedRow { get; set; }

    /// <summary>
    ///     Gets the names and the texts of the selected assembly.
    /// </summary>
    public IReadOnlyList<NamedValue> Values => SelectedRow is { } row
        ?
        [
            new NamedValue { Name = "Version", Text = row.Module.Version },
            new NamedValue { Name = LoadContextHeader, Text = row.Module.LoadContext },
            new NamedValue { Name = "Order", Text = row.Order.ToString(CultureInfo.InvariantCulture) },
            new NamedValue { Name = "Path", Text = row.PathText },
            new NamedValue { Name = "Full name", Text = row.Module.FullName }
        ]
        : [];

    /// <summary>
    ///     Gets the other assemblies with the name of the selected one.
    /// </summary>
    public IReadOnlyList<ModuleRow> Copies => [.._modules.Where(module => module != SelectedRow && module.Module.Name.Equals(SelectedRow?.Module.Name, StringComparison.OrdinalIgnoreCase))];

    /// <summary>
    ///     Gets a value indicating whether the filters hide every assembly.
    /// </summary>
    public bool IsEmpty => _modules.Count > 0 && Rows.Count == 0;

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        var section = (ModulesViewModel)source;

        ShowModules(section._modules);
        SelectedFilter = section.SelectedFilter;
        SearchText = section.SearchText;
        SelectedRow = section.SelectedRow;
    }

    /// <summary>
    ///     Selects an assembly that the filters can hide.
    /// </summary>
    /// <param name="row">The assembly.</param>
    public void Show(ModuleRow row)
    {
        if (!Rows.Contains(row))
        {
            ClearFilters();
        }

        SelectedRow = row;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _contract.GetAsync(cancellationToken);
            ShowModules([..result.Modules.Select(static (module, index) => new ModuleRow(module, index + 1))]);
            ErrorMessage = null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException or ObjectDisposedException)
        {
        }
        catch (RemoteRpcException exception)
        {
            LogReadingFailed(_logger, exception);
            ErrorMessage = exception.UserMessage;
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedFilter = LoadContextFilters[0];
    }

    partial void OnSearchTextChanged(string value)
    {
        UpdateRows();
    }

    partial void OnSelectedFilterChanged(LoadContextFilter? value)
    {
        UpdateRows();
    }

    private void ShowModules(IReadOnlyList<ModuleRow> modules)
    {
        if (modules.SequenceEqual(_modules))
        {
            return;
        }

        var loadContext = SelectedFilter?.LoadContext;
        _modules = modules;
        LoadContextFilters =
        [
            CreateFilterOfAll(),
            ..modules
                .CountBy(static module => module.Module.LoadContext)
                .OrderBy(static context => context.Key, StringComparer.OrdinalIgnoreCase)
                .Select(static context => new LoadContextFilter(context.Key, context.Key, context.Value))
        ];

        SelectedFilter = LoadContextFilters.FirstOrDefault(filter => filter.LoadContext == loadContext) ?? LoadContextFilters[0];

        UpdateRows();
        OnPropertyChanged(nameof(Copies));
    }

    private void UpdateRows()
    {
        var text = SearchText.Trim();
        var loadContext = SelectedFilter?.LoadContext;
        var selectedRow = SelectedRow;

        Rows = [.._modules.Where(module => (loadContext is null || module.Module.LoadContext == loadContext) && module.Matches(text))];
        SelectedRow = selectedRow is not null && Rows.Contains(selectedRow) ? selectedRow : Rows.FirstOrDefault();
    }

    private LoadContextFilter CreateFilterOfAll()
    {
        return new LoadContextFilter(HasLoadContexts ? "All load contexts" : "All domains", LoadContext: null, _modules.Count);
    }

    [LoggerMessage(LogLevel.Warning, "The reading of the assemblies failed")]
    private static partial void LogReadingFailed(ILogger logger, Exception exception);
}
