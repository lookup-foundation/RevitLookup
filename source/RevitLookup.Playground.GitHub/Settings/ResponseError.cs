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

namespace RevitLookup.Playground.GitHub.Settings;

/// <summary>
///     Determines how the emulated GitHub fails a request.
/// </summary>
internal enum ResponseError
{
    /// <summary>
    ///     Every request succeeds.
    /// </summary>
    None,

    /// <summary>
    ///     The connection closes without a response. A running download stops.
    /// </summary>
    Connection,

    /// <summary>
    ///     The response has the status 403, as after 60 requests in one hour.
    /// </summary>
    RequestLimit,

    /// <summary>
    ///     The response has the status 500.
    /// </summary>
    ServerError,

    /// <summary>
    ///     The content of a downloaded file differs from its checksum in the release.
    /// </summary>
    DamagedFile
}
