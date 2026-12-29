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

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Defines a contract that verifies the publisher of a downloaded installer.
/// </summary>
internal interface ISignatureVerifier
{
    /// <summary>
    ///     Determines whether the publisher of the installed RevitLookup signed a file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns><see langword="true" /> if the signature is valid and has the same publisher; otherwise, <see langword="false" />.</returns>
    bool IsSignedByPublisher(string path);
}
