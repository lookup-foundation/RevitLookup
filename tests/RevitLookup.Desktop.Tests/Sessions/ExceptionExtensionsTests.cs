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

using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Tests.Sessions;

internal sealed class ExceptionExtensionsTests
{
    [Test]
    [MethodDataSource(nameof(CreateFailures))]
    public async Task IsConnectionClosed_FailedRequest_DistinguishesErrorOfAddin(Exception exception, bool isConnectionClosed)
    {
        // Assert
        await Assert.That(exception.IsConnectionClosed).IsEqualTo(isConnectionClosed);
    }

    public static IEnumerable<Func<(Exception Exception, bool IsConnectionClosed)>> CreateFailures()
    {
        yield return static () => (new ConnectionLostException(), true);
        yield return static () => (new ObjectDisposedException(nameof(JsonRpc)), true);
        yield return static () => (new IOException("Broken pipe"), true);
        yield return static () => (new RemoteInvocationException("The element was not found", errorCode: 0, errorData: null), false);
        yield return static () => (new OperationCanceledException(), false);
    }
}
