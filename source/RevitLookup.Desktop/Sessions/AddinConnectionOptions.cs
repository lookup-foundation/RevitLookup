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

using System.ComponentModel.DataAnnotations;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Represents the pipe of the add-in that starts the window process.
/// </summary>
internal sealed class AddinConnectionOptions
{
    /// <summary>
    ///     Gets or sets the name of the pipe.
    /// </summary>
    [Required]
    public string PipeName { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the time to wait for the pipe.
    /// </summary>
    /// <value>The default value is 10 seconds.</value>
    public TimeSpan ConnectTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
