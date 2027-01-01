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

using System.Text.Json.Serialization;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows.Placement;
using RevitLookup.Ipc.Mcp;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Contains the JSON contracts of the settings files.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(BottomPanelSettings))]
[JsonSerializable(typeof(ComparisonSettings))]
[JsonSerializable(typeof(DetailsSettings))]
[JsonSerializable(typeof(EventSettings))]
[JsonSerializable(typeof(GeneralSettings))]
[JsonSerializable(typeof(GeometrySettings))]
[JsonSerializable(typeof(McpServerSettings))]
[JsonSerializable(typeof(MemberListSettings))]
[JsonSerializable(typeof(PinnedMembers))]
[JsonSerializable(typeof(WindowPlacement))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
