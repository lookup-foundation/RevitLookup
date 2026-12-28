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

using Avalonia.Controls;

namespace RevitLookup.Desktop.Workspace;

/// <summary>
///     Represents the bar with the buttons of the panel at the bottom and the summary of the open object.
/// </summary>
internal sealed partial class WorkspaceStatusView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="WorkspaceStatusView" /> class.
    /// </summary>
    public WorkspaceStatusView()
    {
        InitializeComponent();
    }
}
