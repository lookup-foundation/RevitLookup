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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Workspace;

namespace RevitLookup.Desktop.Model;

/// <summary>
///     Represents the section Model.
/// </summary>
/// <param name="explorer">The tree with the elements of the open documents.</param>
/// <param name="inspector">The open objects.</param>
/// <param name="bottomPanel">The panel at the bottom of the window.</param>
/// <param name="windowService">The service that opens a value in a new window.</param>
internal sealed class ModelViewModel([FromKeyedServices(Section.Model)] ExplorerViewModel explorer, InspectorViewModel inspector, BottomPanelViewModel bottomPanel, IWindowService windowService) : WorkspaceViewModel(Section.Model, explorer, inspector, bottomPanel, windowService);
