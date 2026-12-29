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

using RevitLookup.Contracts.Connections;

namespace RevitLookup.Contracts.Tests.Connections;

internal sealed class UnsharedMemoryPoolTests
{
    [Test]
    public async Task Rent_BufferReleasedTwice_ReturnsSeparateBuffers()
    {
        // Arrange
        var releasedBuffer = UnsharedMemoryPool.Instance.Rent();
        releasedBuffer.Dispose();
        releasedBuffer.Dispose();

        // Act
        using var firstBuffer = UnsharedMemoryPool.Instance.Rent();
        using var secondBuffer = UnsharedMemoryPool.Instance.Rent();
        firstBuffer.Memory.Span.Fill(1);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(releasedBuffer.Memory.ToArray()).All(static value => value is 0);
            await Assert.That(secondBuffer.Memory.ToArray()).All(static value => value is 0);
        }
    }

    [Test]
    [Arguments(-1, 4096)]
    [Arguments(100_000, 100_000)]
    public async Task Rent_Size_ReturnsBufferOfSize(int minimumSize, int expectedSize)
    {
        // Act
        using var buffer = UnsharedMemoryPool.Instance.Rent(minimumSize);

        // Assert
        await Assert.That(buffer.Memory.Length).IsEqualTo(expectedSize);
    }
}
