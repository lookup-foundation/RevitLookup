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

using System.Text;

namespace RevitLookup.Desktop.Sections.RevitIni.Format;

/// <summary>
///     Creates the encoding of a text file without a byte order mark.
/// </summary>
internal static class SystemEncoding
{
    /// <summary>
    ///     Creates the encoding of the language of Windows.
    /// </summary>
    /// <returns>The encoding, which rejects a character without a code.</returns>
    /// <remarks>Another system has no such encoding. The result is Latin-1, which preserves every byte.</remarks>
    public static Encoding Create()
    {
        var codePage = CodePagesEncodingProvider.Instance.GetEncoding(0)?.CodePage ?? Encoding.Latin1.CodePage;

        return CodePagesEncodingProvider.Instance.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback) ?? Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    }
}
