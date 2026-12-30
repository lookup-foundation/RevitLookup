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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Contracts.Tests.Errors;

internal sealed class ContractExceptionTests
{
    [Test]
    [Arguments(WaitReason.DialogOpen, "Revit did not process the request within its time limit. Close the open dialog and repeat the request.")]
    [Arguments(WaitReason.CommandActive, "Revit did not process the request within its time limit. Finish the active command and repeat the request.")]
    [Arguments(WaitReason.ScriptActive, "Revit did not process the request within its time limit. Wait for the end of the script and repeat the request.")]
    [Arguments(WaitReason.UnknownFutureValue, "Revit did not process the request within its time limit. Repeat the request.")]
    public async Task Message_RequestTimeout_StatesNextAction(WaitReason waitReason, string message)
    {
        // Act
        var exception = new ContractException(new RequestTimeoutError { WaitReason = waitReason });

        // Assert
        await Assert.That(exception.Message).IsEqualTo(message);
    }

    [Test]
    public async Task Message_RevitRejected_ContainsMessagesOfRevit()
    {
        // Act
        var exception = new ContractException(new RevitRejectedError { Messages = ["The walls overlap.", "The room isn't enclosed."] });

        // Assert
        await Assert.That(exception.Message).IsEqualTo("Revit rolled back the transaction: The walls overlap. The room isn't enclosed.");
    }
}
