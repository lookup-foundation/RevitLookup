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

using Installer.Msi.Abstractions.Installation;
using TUnit.Core.Interfaces;
using WixToolset.Dtf.WindowsInstaller;

namespace Installer.Tests.Packages;

internal sealed class CreatedPackages : IAsyncInitializer, IDisposable
{
    private readonly Dictionary<int, Dictionary<InstallationMode, string>> _packages = [];
    private PackageContent? _content;

    public async Task InitializeAsync()
    {
        _content = new PackageContent();
        _packages[2026] = await _content.CreatePackagesAsync("2026.1.4", CancellationToken.None);
        _packages[2027] = await _content.CreatePackagesAsync("2027.0.4", CancellationToken.None);
    }

    public string[][] Read(int revitVersion, InstallationMode mode, string query)
    {
        using var database = new Database(_packages[revitVersion][mode], DatabaseOpenMode.ReadOnly);
        using var view = database.OpenView(query);
        view.Execute();

        var rows = new List<string[]>();
        while (view.Fetch() is { } record)
        {
            using (record)
            {
                rows.Add([.. Enumerable.Range(1, record.FieldCount).Select(record.GetString)]);
            }
        }

        return [.. rows];
    }

    public void Dispose()
    {
        _content?.Dispose();
    }
}
