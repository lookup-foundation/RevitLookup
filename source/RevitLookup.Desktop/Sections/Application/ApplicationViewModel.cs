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
using RevitLookup.Desktop.Sections.Workspace;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Sections.Application;

/// <summary>
///     Represents the section Application.
/// </summary>
/// <param name="explorer">The tree with the running Revit and its entry points.</param>
/// <param name="inspector">The open objects.</param>
/// <param name="waitTimer">The time during which a dialog or a command blocks Revit.</param>
/// <param name="windowService">The service that opens a new window.</param>
internal sealed class ApplicationViewModel([FromKeyedServices(Section.Application)] ExplorerViewModel explorer, InspectorViewModel inspector, RevitWaitTimer waitTimer, IWindowService windowService) : WorkspaceViewModel(Section.Application, explorer, inspector, waitTimer, windowService);
