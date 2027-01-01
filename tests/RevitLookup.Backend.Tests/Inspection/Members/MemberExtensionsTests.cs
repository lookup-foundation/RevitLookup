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

using System.Reflection;
using System.Windows.Input;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Inspection.Members;

internal sealed class MemberExtensionsTests
{
    [Test]
    [MethodDataSource(nameof(GetMethods))]
    public async Task IsRead_MethodWithValue_IsTrueOnlyForDotNetRevitAndScript(MethodInfo method, bool isExpected)
    {
        // Act
        var isRead = method.IsRead(method.DeclaringType!);

        // Assert
        await Assert.That(isRead).IsEqualTo(isExpected);
    }

    public static IEnumerable<(MethodInfo Method, bool IsExpected)> GetMethods()
    {
        var script = new { Name = "Check walls" };

        yield return (typeof(Version).GetMethod(nameof(Version.GetHashCode))!, true);
        yield return (script.GetType().GetMethod(nameof(GetHashCode))!, true);
        yield return (typeof(ICommand).GetMethod(nameof(ICommand.CanExecute))!, false);
        yield return (typeof(SampleWall).GetMethod(nameof(SampleWall.DescribeRepair))!, false);
    }
}
