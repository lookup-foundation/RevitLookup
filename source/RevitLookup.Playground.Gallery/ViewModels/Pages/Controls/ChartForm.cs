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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents a form of a chart together with the values that result in it.
/// </summary>
/// <param name="Name">The name of the form.</param>
/// <param name="CardName">The name of the card with the chart.</param>
/// <param name="Declaration">The member without a value.</param>
/// <param name="CreateValue">The function that creates the value of a wall from its index.</param>
internal sealed record ChartForm(string Name, string CardName, InspectedMember Declaration, Func<int, InspectedValue> CreateValue)
{
    /// <summary>
    ///     The number of the walls.
    /// </summary>
    private const int WallCount = 48;

    /// <summary>
    ///     The number of the different marks. The most frequent ones describe less than half of the walls.
    /// </summary>
    private const int MarkCount = 15;

    private const double MillimetersInFoot = 304.8;
    private const string WallClass = "Autodesk.Revit.DB.Wall";

    private static readonly string[] Functions = ["Exterior", "Interior", "Exterior", "Foundation", "Interior", "Exterior", "Retaining", "Exterior"];

    /// <summary>
    ///     The number of the points of the compass from the Y axis to the direction of a wall.
    /// </summary>
    private static readonly int[] Directions = [0, 2, 4, 6, 0, 4, 0, 2, 4, 1, 0, 4];

    private static readonly string[] TypeNames =
    [
        "Exterior - Brick and CMU on Metal Stud with Rigid Insulation",
        "Interior - 135 mm Partition with a 2-hour Fire Rating",
        "Exterior - Brick and CMU on Metal Stud with Rigid Insulation",
        "Foundation - 300 mm Concrete with Waterproofing Membrane",
        "Exterior - EIFS on Metal Stud with a Continuous Air Barrier",
        "Interior - 135 mm Partition with a 2-hour Fire Rating"
    ];

    /// <summary>
    ///     Gets the forms of the charts.
    /// </summary>
    public static IReadOnlyList<ChartForm> All { get; } =
    [
        new("Bars", "Function", CreateProperty("Function", "String"), static index => new TextValue { Text = Functions[index % Functions.Length] }),
        new("Ranges of numbers", "Length", CreateProperty("Length", "Double"), static index => CreateLength(1_200 + 300 * (index % 7 + index % 9))),
        new("Directions", "Orientation", CreateProperty("Orientation", "XYZ"), static index => CreateDirection(Directions[index % Directions.Length])),
        new("Long names", "Name", CreateProperty("Name", "String"), static index => new TextValue { Text = TypeNames[index % TypeNames.Length] }),
        new("Many values", "Mark", CreateProperty("Mark", "String") with { Kind = MemberKind.Parameter }, static index => new TextValue { Text = $"W-{index % MarkCount + 1:00}" }),
        new("One value", "Empty parameters", CreateProperty("Comments", "String") with { Kind = MemberKind.Parameter, CanWrite = true }, static _ => new TextValue { Text = string.Empty })
    ];

    /// <summary>
    ///     Compares the walls, whose members have the values of the forms.
    /// </summary>
    /// <param name="services">The services of the window.</param>
    /// <param name="layout">The layout of the comparison.</param>
    /// <returns>The step of the comparison with a row or a card for each member.</returns>
    public static ComparisonStep CreateStep(IServiceProvider services, ComparisonLayout layout)
    {
        var options = ActivatorUtilities.CreateInstance<ComparisonOptions>(services);
        options.Layout = layout;
        options.HasCommonValues = false;

        var step = ActivatorUtilities.CreateInstance<ComparisonStep>(services, CreateTarget(), options, ActivatorUtilities.CreateInstance<MemberListOptions>(services));
        step.Start();

        return step;
    }

    private static SelectionTarget CreateTarget()
    {
        // A comparison without the members of a filter reads its objects again, and Revit has no sample walls
        var comparison = new ObjectComparison(WallCount) { Filter = new MemberFilter { IncludeFields = true, IncludePrivateMembers = true, IncludeRootMembers = true, IncludeStaticMembers = true } };
        foreach (var index in Enumerable.Range(0, WallCount))
        {
            var wall = new InspectedObject { ObjectId = $"{index}", Path = string.Empty, Name = $"Wall {index}", Type = WallClass, BaseTypes = [], Actions = [] };

            comparison.Add(index, wall, [.. All.Select(form => form.Declaration with { State = MemberState.Evaluated, Value = form.CreateValue(index) })]);
        }

        return new SelectionTarget { Name = "Walls", SelectedIds = [.. Enumerable.Range(0, WallCount).Select(static index => $"{index}")], Comparison = comparison };
    }

    private static InspectedMember CreateProperty(string name, string returnType)
    {
        return new InspectedMember { Kind = MemberKind.Property, Name = name, DeclaringType = WallClass, ReturnType = returnType, CanWrite = false, State = MemberState.Pending };
    }

    private static QuantityValue CreateLength(double millimeters)
    {
        return new QuantityValue { Text = $"{millimeters} mm", Value = millimeters, Unit = "mm", InternalValue = millimeters / MillimetersInFoot };
    }

    private static VectorValue CreateDirection(int point)
    {
        var (x, y) = Math.SinCos(point * Math.PI / 4);

        return new VectorValue { Text = $"({x:0.###;-0.###;0}, {y:0.###;-0.###;0}, 0)", X = x, Y = y, Z = 0 };
    }
}
