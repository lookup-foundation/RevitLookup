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

namespace RevitLookup.Desktop.About.Software;

/// <summary>
///     Represents the third-party software that RevitLookup contains.
/// </summary>
internal sealed class SoftwareListViewModel
{
    /// <summary>
    ///     Gets the software in the order of the names.
    /// </summary>
    public IReadOnlyList<SoftwareItem> Items { get; } =
    [
        new(".NET", new Uri("https://github.com/dotnet/runtime"), "MIT"),
        new("Avalonia", new Uri("https://github.com/AvaloniaUI/Avalonia"), "MIT"),
        new("CommunityToolkit.Mvvm", new Uri("https://github.com/CommunityToolkit/dotnet"), "MIT"),
        new("Fluent System Icons", new Uri("https://github.com/microsoft/fluentui-system-icons"), "MIT"),
        new("Humanizer", new Uri("https://github.com/Humanizr/Humanizer"), "MIT"),
        new("Inter", new Uri("https://github.com/rsms/inter"), "OFL-1.1"),
        new("LiveMarkdown.Avalonia", new Uri("https://github.com/DearVa/LiveMarkdown.Avalonia"), "Apache-2.0"),
        new("LookupEngine", new Uri("https://github.com/lookup-foundation/LookupEngine"), "MIT"),
        new("LookupFoundation.UI.Avalonia", new Uri("https://github.com/lookup-foundation/desktop-ui-avalonia"), "MIT"),
        new("Markdig", new Uri("https://github.com/xoofx/markdig"), "BSD-2-Clause"),
        new("Model Context Protocol SDK", new Uri("https://github.com/modelcontextprotocol/csharp-sdk"), "Apache-2.0"),
        new("PolyType", new Uri("https://github.com/eiriktsarpalis/PolyType"), "MIT"),
        new("ProDataGrid", new Uri("https://github.com/wieslawsoltes/ProDataGrid"), "MIT"),
        new("SkiaSharp", new Uri("https://github.com/mono/SkiaSharp"), "MIT"),
        new("StreamJsonRpc", new Uri("https://github.com/microsoft/vs-streamjsonrpc"), "MIT"),
        new("TextMateSharp", new Uri("https://github.com/danipen/TextMateSharp"), "MIT"),
        new("Tomlyn", new Uri("https://github.com/xoofx/Tomlyn"), "BSD-2-Clause"),
        new("TreeDataGrid", new Uri("https://github.com/wieslawsoltes/TreeDataGrid"), "MIT")
    ];
}
