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

using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Represents the data templates of all values that <see cref="ValueFormatter" /> creates.
/// </summary>
internal sealed partial class ContentTemplates : DataTemplates
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ContentTemplates" /> class.
    /// </summary>
    public ContentTemplates()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
