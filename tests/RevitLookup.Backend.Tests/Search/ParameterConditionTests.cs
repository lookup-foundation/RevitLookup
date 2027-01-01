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

using RevitLookup.Backend.Search;

namespace RevitLookup.Backend.Tests.Search;

internal sealed class ParameterConditionTests
{
    [Test]
    [Arguments("Length > 5000", "Length", ">", "5000")]
    [Arguments("Unconnected Height>=2.5", "Unconnected Height", ">=", "2.5")]
    [Arguments(" Area < 10 ", "Area", "<", "10")]
    [Arguments("Area<=10", "Area", "<=", "10")]
    [Arguments("Comments != a=b", "Comments", "!=", "a=b")]
    [Arguments("Mark =", "Mark", "=", "")]
    public async Task TryParse_Comparison_ReturnsItsParts(string text, string parameterName, string comparison, string value)
    {
        // Act
        var isParsed = ParameterCondition.TryParse(text, out var condition);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isParsed).IsTrue();
            await Assert.That(condition).IsEqualTo(new ParameterCondition(parameterName, GetOperator(comparison), value));
        }
    }

    [Test]
    [Arguments("")]
    [Arguments("Length")]
    [Arguments("> 5000")]
    [Arguments("Length ! 5000")]
    public async Task TryParse_OtherText_ReturnsFalse(string text)
    {
        // Act
        var isParsed = ParameterCondition.TryParse(text, out var condition);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isParsed).IsFalse();
            await Assert.That(condition).IsNull();
        }
    }

    [Test]
    [Arguments("Length = 6000", 6000.0000000001, true)]
    [Arguments("Length > 6000", 6000.0000000001, false)]
    [Arguments("Length >= 6000", 5999.9999999999, true)]
    [Arguments("Length != 6000", 6000.4, false)]
    [Arguments("Length != 6000", 6001, true)]
    [Arguments("Length < 6000", 5999, true)]
    [Arguments("Length < 6000", 6000, false)]
    [Arguments("Length <= 6000", 6001, false)]
    [Arguments("Length < -1.5e3", -2000, true)]
    [Arguments("Length != long", 6000, false)]
    [Arguments("Length < 6000,5", 5999, false)]
    public async Task IsMatch_Number_ComparesWithAccuracy(string text, double number, bool expectedResult)
    {
        // Arrange
        ParameterCondition.TryParse(text, out var condition);

        // Act
        var isMatch = condition!.IsMatch(number, accuracy: 1);

        // Assert
        await Assert.That(isMatch).IsEqualTo(expectedResult);
    }

    [Test]
    [Arguments("Comments = load-bearing", "Load-bearing", true)]
    [Arguments("Comments != Load-bearing", "Load-bearing", false)]
    [Arguments("Comments =", "", true)]
    [Arguments("Comments > a", "b", true)]
    [Arguments("Structural = Yes", "No", false)]
    public async Task IsMatch_Text_IgnoresCase(string text, string value, bool expectedResult)
    {
        // Arrange
        ParameterCondition.TryParse(text, out var condition);

        // Act
        var isMatch = condition!.IsMatch(value);

        // Assert
        await Assert.That(isMatch).IsEqualTo(expectedResult);
    }

    private static ComparisonOperator GetOperator(string text)
    {
        return text switch
        {
            ">" => ComparisonOperator.Greater,
            ">=" => ComparisonOperator.GreaterOrEqual,
            "<" => ComparisonOperator.Less,
            "<=" => ComparisonOperator.LessOrEqual,
            "!=" => ComparisonOperator.NotEqual,
            _ => ComparisonOperator.Equal
        };
    }
}
