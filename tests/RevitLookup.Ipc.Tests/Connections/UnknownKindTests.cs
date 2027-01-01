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

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Ipc.Connections;
using StreamJsonRpc;
using TUnit.Assertions.Enums;

namespace RevitLookup.Ipc.Tests.Connections;

internal sealed class UnknownKindTests
{
    [Test]
    public async Task GetPreview_UnknownKind_ReturnsUnknownPreview(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = ConnectToLaterAddin("inspection/getPreview", static (JsonElement _) => Parse("""{"kind":"hologram","projector":3}"""));

        // Act
        var preview = await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = "o:41" }, cancellationToken);

        // Assert
        await Assert.That(preview).IsEqualTo(new UnknownPreview());
    }

#if NET
    [Test]
    public async Task RunScript_UnknownKind_ReturnsUnknownOutputBetweenOthers(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = ConnectToLaterAddin("scripts/run", static (JsonElement _) => GetOutputsAsync());
        var request = new RunScriptRequest { AssemblyPath = "check-walls.dll", Arguments = [], ShouldCommit = false, MaxItemCount = 30, MaxTextLength = 80 };
        var outputs = new List<ScriptOutput>();

        // Act
        await foreach (var output in connection.Client.Scripts.RunAsync(request, cancellationToken))
        {
            outputs.Add(output);
        }

        // Assert
        ScriptOutput[] expectedOutputs = [new TextOutput { Text = "42 walls" }, new UnknownOutput(), new ExitOutput { ExitCode = 0, HasUndoneChanges = false }];
        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);

        static async IAsyncEnumerable<JsonElement> GetOutputsAsync()
        {
            await Task.Yield();
            yield return Parse("""{"kind":"text","text":"42 walls"}""");
            yield return Parse("""{"kind":"hologram","projector":3}""");
            yield return Parse("""{"kind":"exit","exitCode":0,"hasUndoneChanges":false}""");
        }
    }
#endif

    private static Connection ConnectToLaterAddin(string method, Delegate response)
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        var formatter = new SystemTextJsonFormatter { JsonSerializerOptions = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() } };
        var addin = new JsonRpc(new HeaderDelimitedMessageHandler(addinStream, formatter));
        addin.AddLocalRpcMethod(method, response);
        addin.StartListening();

        return new Connection(addin, AddinClient.Open(clientStream, NullLogger.Instance));
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);

        return document.RootElement.Clone();
    }

    private sealed record Connection(JsonRpc Addin, AddinClient Client) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            Client.Dispose();
            Addin.Dispose();
        }
    }
}
