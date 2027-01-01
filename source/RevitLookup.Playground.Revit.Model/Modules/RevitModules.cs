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

using RevitLookup.Contracts.Modules;

namespace RevitLookup.Playground.Revit.Model.Modules;

/// <summary>
///     Creates the assemblies that Revit, its runtime, and the add-ins load.
/// </summary>
/// <remarks>Several add-ins contain different versions of the same assembly, as in a Revit of a person.</remarks>
internal static class RevitModules
{
    private const int FirstVersionWithLoadContexts = 2025;

    private static readonly string[] RevitAssemblies = ["RevitAPI", "RevitAPIUI", "RevitAPIIFC", "RevitAPIMacros", "RevitDBAPI", "UIFramework", "UIFrameworkServices"];

    private static readonly string[] CoreAssemblies =
    [
        "System.Collections", "System.Collections.Concurrent", "System.Collections.Immutable", "System.ComponentModel", "System.Console", "System.Diagnostics.Process", "System.IO.Pipes", "System.Linq", "System.Linq.Expressions", "System.Memory",
        "System.Net.Http", "System.ObjectModel", "System.Private.CoreLib", "System.Private.Uri", "System.Private.Xml", "System.Reflection.Metadata", "System.Runtime", "System.Security.Cryptography", "System.Text.Json", "System.Text.RegularExpressions", "System.Threading"
    ];

    private static readonly string[] DesktopAssemblies = ["PresentationCore", "PresentationFramework", "System.Xaml", "UIAutomationTypes", "WindowsBase"];
    private static readonly string[] FrameworkAssemblies = ["Microsoft.CSharp", "PresentationCore", "PresentationFramework", "System", "System.Core", "System.Data", "System.Drawing", "System.Net.Http", "System.Numerics", "System.Windows.Forms", "System.Xaml", "System.Xml", "System.Xml.Linq", "WindowsBase"];

    /// <summary>
    ///     Creates the assemblies.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="productVersion">The installed version of RevitLookup.</param>
    /// <returns>The assemblies in the order of their loading.</returns>
    public static IReadOnlyList<LoadedModule> Create(int revitVersion, string productVersion)
    {
        IEnumerable<LoadedModule> modules = [.. CreateRuntimeModules(revitVersion), .. CreateRevitModules(revitVersion), .. CreateAddinModules(revitVersion, productVersion)];

        return modules.ToArray();
    }

    private static IEnumerable<LoadedModule> CreateRuntimeModules(int revitVersion)
    {
        if (revitVersion < FirstVersionWithLoadContexts)
        {
            const string folder = @"C:\Windows\Microsoft.NET\Framework64\v4.0.30319";

            return FrameworkAssemblies.Prepend("mscorlib").Select(name => CreateModule(name, "4.0.0.0", GetDefaultContext(revitVersion), folder));
        }

        var runtimeVersion = revitVersion < 2027 ? 8 : 10;

        return CoreAssemblies.Select(name => CreateRuntimeModule(name, "Microsoft.NETCore.App"))
            .Concat(DesktopAssemblies.Select(name => CreateRuntimeModule(name, "Microsoft.WindowsDesktop.App")));

        LoadedModule CreateRuntimeModule(string name, string framework)
        {
            return CreateModule(name, $"{runtimeVersion}.0.0.0", GetDefaultContext(revitVersion), $@"C:\Program Files\dotnet\shared\{framework}\{runtimeVersion}.0.4");
        }
    }

    private static IEnumerable<LoadedModule> CreateRevitModules(int revitVersion)
    {
        var folder = $@"C:\Program Files\Autodesk\Revit {revitVersion}";
        var (revitAssemblyVersion, windowsAssemblyVersion) = GetRevitVersions(revitVersion);

        return RevitAssemblies.Select(name => CreateModule(name, revitAssemblyVersion, GetDefaultContext(revitVersion), folder))
            .Append(CreateModule("AdWindows", windowsAssemblyVersion, GetDefaultContext(revitVersion), folder))
            .Append(CreateModule("Newtonsoft.Json", "13.0.0.0", GetDefaultContext(revitVersion), folder));
    }

    private static IEnumerable<LoadedModule> CreateAddinModules(int revitVersion, string productVersion)
    {
        const string addinsFolder = @"C:\ProgramData\Autodesk\Revit\Addins";

        return
        [
            .. CreateAddin("RevitLookup", $@"C:\ProgramData\Autodesk\ApplicationPlugins\RevitLookup.bundle\Contents\{revitVersion}", ("RevitLookup", $"{productVersion}.0"), ("RevitLookup.Contracts", $"{productVersion}.0"), ("LookupEngine", "3.0.0.0"), ("StreamJsonRpc", "2.26.0.0")),
            .. CreateAddin("Dynamo", $@"C:\Program Files\Autodesk\Revit {revitVersion}\AddIns\DynamoForRevit", ("DynamoCore", "3.4.0.0"), ("DynamoCoreWpf", "3.4.0.0"), ("DynamoRevitDS", "3.4.0.0"), ("Newtonsoft.Json", "13.0.0.0"), ("ProtoGeometry", "3.4.0.0"), ("RevitNodes", "3.4.0.0"), ("RevitServices", "3.4.0.0")),
            .. CreateAddin("Office Tools", $@"{addinsFolder}\{revitVersion}\OfficeTools", ("OfficeTools", "1.4.0.0"), ("DoorTools", "1.4.0.0"), ("CommunityToolkit.Mvvm", "8.2.0.0"), ("Newtonsoft.Json", "13.0.0.0")),
            .. CreateAddin("Batch Print", $@"{addinsFolder}\{revitVersion}\BatchPrint", ("BatchPrint", "2.1.0.0"), ("Newtonsoft.Json", "12.0.0.0"), ("PdfSharp", "1.50.5147.0")),
            new LoadedModule { Name = "Microsoft.Scripting.Generated", Version = "0.0.0.0", FullName = GetFullName("Microsoft.Scripting.Generated", "0.0.0.0"), LoadContext = GetDefaultContext(revitVersion) }
        ];

        IEnumerable<LoadedModule> CreateAddin(string name, string folder, params IEnumerable<(string Name, string Version)> assemblies)
        {
            var loadContext = revitVersion < FirstVersionWithLoadContexts ? GetDefaultContext(revitVersion) : name;

            return assemblies.Select(assembly => CreateModule(assembly.Name, assembly.Version, loadContext, folder));
        }
    }

    /// <summary>
    ///     Returns the versions of <c>RevitAPI</c> and <c>AdWindows</c> in the last update of a Revit version.
    /// </summary>
    private static (string RevitAssembly, string WindowsAssembly) GetRevitVersions(int revitVersion)
    {
        return revitVersion switch
        {
            2021 => ("21.0.0.0", "3.0.4.0"),
            2022 => ("22.0.0.0", "3.1.7.0"),
            2023 => ("23.0.0.0", "4.0.0.6"),
            2024 => ("24.3.60.0", "5.0.3.1"),
            2025 => ("25.4.60.0", "5.1.2.1"),
            2026 => ("26.4.10.0", "5.2.0.2"),
            _ => ("27.4.0.0", "5.4.6.3")
        };
    }

    /// <summary>
    ///     Returns the name of the application domain in .NET Framework or of the default load context in .NET.
    /// </summary>
    private static string GetDefaultContext(int revitVersion)
    {
        return revitVersion < FirstVersionWithLoadContexts ? "DefaultDomain" : "Default";
    }

    private static LoadedModule CreateModule(string name, string version, string loadContext, string folder)
    {
        return new LoadedModule { Name = name, Version = version, FullName = GetFullName(name, version), LoadContext = loadContext, Path = $@"{folder}\{name}.dll" };
    }

    private static string GetFullName(string name, string version)
    {
        var publicKeyToken = name switch
        {
            "mscorlib" or "System" or "System.Core" or "System.Data" or "System.Numerics" or "System.Windows.Forms" or "System.Xaml" or "System.Xml" or "System.Xml.Linq" => "b77a5c561934e089",
            "PresentationCore" or "PresentationFramework" or "UIAutomationTypes" or "WindowsBase" => "31bf3856ad364e35",
            "System.Private.CoreLib" => "7cec85d7bea7798e",
            "System.Private.Uri" or "System.Runtime" => "b03f5f7f11d50a3a",
            "Newtonsoft.Json" => "30ad4fe6b2a6aeed",
            _ => "null"
        };

        return $"{name}, Version={version}, Culture=neutral, PublicKeyToken={publicKeyToken}";
    }
}
