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

using System.Globalization;
using System.Net.Sockets;
using Avalonia.Media.Imaging;
using ProMarkdown.Services;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Loads the pictures of the notes and describes a failure for a person.
/// </summary>
/// <remarks>The notes show the message of the exception in the place of the picture.</remarks>
internal sealed class ReleasePictureLoader : IMarkdownImageLoader
{
    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">The picture is not available.</exception>
    public async Task<Bitmap> LoadAsync(MarkdownImageLoadRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await DefaultMarkdownImageLoader.Instance.LoadAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is { } statusCode)
        {
            throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"the server returned error {(int)statusCode}"), exception);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or SocketException or TimeoutException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new InvalidOperationException("the connection failed", exception);
        }
    }
}
