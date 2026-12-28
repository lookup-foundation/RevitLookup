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

using Avalonia.Data.Converters;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.ControlPanel;

/// <summary>
///     Contains the converters of the control panel.
/// </summary>
internal static class ControlPanelConverters
{
    /// <summary>
    ///     Converts a <see cref="ModelSize" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter ModelSizeToText = new FuncValueConverter<ModelSize, string>(static modelSize => modelSize switch
    {
        ModelSize.Empty => "Empty project",
        ModelSize.Small => "Office building",
        ModelSize.Large => "300,000 elements",
        _ => $"{modelSize}"
    });

    /// <summary>
    ///     Converts a <see cref="ResponseDelay" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter ResponseDelayToText = new FuncValueConverter<ResponseDelay, string>(static delay => delay switch
    {
        ResponseDelay.None => "No delay",
        ResponseDelay.Short => "0.1 seconds",
        ResponseDelay.Long => "1 second",
        _ => $"{delay}"
    });
}
