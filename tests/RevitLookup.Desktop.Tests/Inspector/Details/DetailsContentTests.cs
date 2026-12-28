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

using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

internal sealed class DetailsContentTests
{
    private static readonly InspectedObject InspectedObject = new()
    {
        ObjectId = "1",
        Path = "Application",
        Name = "Application",
        Description = "Autodesk Revit 2027",
        Type = "System.Collections.Generic.List`1[Autodesk.Revit.DB.ElementId]",
        BaseTypes = ["System.Object"],
        Actions = []
    };

    // The difference of the first coordinates is 900.299999999988 in the type double
    private static readonly ShapePreview Box = new()
    {
        ShapeKind = ShapeKind.BoundingBox,
        DocumentId = "d:1",
        Path = "875211",
        Points =
        [
            new ShapePoint { XMillimeters = 100_000.1, YMillimeters = 0, ZMillimeters = -50 },
            new ShapePoint { XMillimeters = 100_900.4, YMillimeters = 200.25, ZMillimeters = 2050 }
        ],
        Triangles = [],
        Lines = []
    };

    private static readonly RoomBoundaryPreview Room = new() { Loops = [CreateSquare(Math.Sqrt(47_641_234))] };

    private static readonly SheetPreview Sheet = new()
    {
        WidthMillimeters = 279.4,
        HeightMillimeters = 215.875,
        Viewports = [new SheetViewport { Name = "Level 1", XMillimeters = 10, YMillimeters = 10, WidthMillimeters = 100, HeightMillimeters = 100 }]
    };

    private const string DoubleType = "System.Double";

    public static IEnumerable<Func<(InspectedValue Value, string[] Facts)>> GetValues()
    {
        yield return () => (new BooleanValue { Value = true, Text = "true" }, ["Value: true"]);
        yield return () => (new QuantityValue { Value = 200, Unit = "mm", InternalValue = 0.65616797900262469, Text = "200 mm" }, ["Value: 200 mm", "Internal units: 0.6561679790026247"]);
        yield return () => (new ColorValue { Hex = "#FF0000", Text = "#FF0000" }, ["HEX: #FF0000", "RGB: 255, 0, 0", "HSL: 0°, 100 %, 50 %"]);
        yield return () => (new FileValue { Path = @"C:\Models\Office.rvt", Text = @"C:\Models\Office.rvt" }, ["Name: Office.rvt", @"Folder: C:\Models\"]);
        yield return () => (new ForgeTypeIdValue { Id = "autodesk.unit.unit:millimeters-1.0.1", Label = "Millimeters", Text = "Millimeters" }, ["Label: Millimeters", "TypeId: autodesk.unit.unit:millimeters-1.0.1"]);
        yield return () => (new ImageValue { ObjectId = "1", WidthPixels = 128, HeightPixels = 96, Text = "128 × 96" }, ["Size: 128 × 96 px"]);
        yield return () => (new CollectionValue { ObjectId = "1", ItemCount = 4, FirstItems = ["A", "B", "C"], Text = "4 items" }, ["Value: 4 items", "Contains: A, B, C, …"]);
        yield return () => (new CollectionValue { ObjectId = "1", ItemCount = 2, FirstItems = ["A", "B"], Text = "2 items" }, ["Value: 2 items", "Contains: A, B"]);
        yield return () => (new CollectionValue { ObjectId = "1", ItemCount = 0, FirstItems = [], Text = "0 items" }, ["Value: 0 items"]);
        yield return () => (new TextValue { Text = new string('a', 60) }, [$"Value: {new string('a', 60)}"]);
        yield return () => (new TextValue { Text = new string('a', 61) }, ["Length: 61 characters"]);
        yield return () => (new TextValue { Text = new string('a', 1000), Length = 12_345 }, ["Length: 12,345 characters"]);
        yield return () => (new VoidValue { Text = "" }, []);
    }

    public static IEnumerable<Func<(ObjectPreview Preview, PreviewKind Kind, int? DecimalDigitCount, string[] Facts)>> GetPreviews()
    {
        yield return static () => (Box, PreviewKind.Shape, null, ["Bounding box: 900.3 × 200.25 × 2100 mm"]);
        yield return static () => (Box, PreviewKind.Shape, 0, ["Bounding box: 900 × 200 × 2100 mm (900.3 × 200.25 × 2100 mm)"]);
        yield return static () => (Room, PreviewKind.RoomBoundary, null, ["Area: 47.641234 m²", "Segments: 4"]);
        yield return static () => (Room, PreviewKind.RoomBoundary, 2, ["Area: 47.64 m² (47.641234 m²)", "Segments: 4"]);
        yield return static () => (Sheet, PreviewKind.Sheet, null, ["Size: 279.4 × 215.875 mm", "Views: 1"]);
        yield return static () => (Sheet, PreviewKind.Sheet, 2, ["Size: 279.4 × 215.88 mm (279.4 × 215.875 mm)", "Views: 1"]);
    }

    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task Create_Value_ContainsFactsOfItsKind(InspectedValue value, string[] facts)
    {
        // Act
        var content = Create(CreateMember(value));

        // Assert
        await Assert.That(GetFacts(content).Where(fact => !fact.StartsWith("Declared in"))).IsEquivalentTo(facts, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(1.0, null, new[] { "Length: 304.8 mm", "Area: 0.09290304 m²", "Volume: 0.028316846592 m³", "Angle: 57.2957795130823°" })]
    [Arguments(1.0, 3, new[] { "Length: 304.8 mm", "Area: 0.093 m²", "Volume: 0.028 m³", "Angle: 57.296°" })]
    [Arguments(0.0005233832795, 2, new[] { "Length: 0.16 mm", "Area: 4.9E-05 m²", "Volume: 1.5E-05 m³", "Angle: 0.03°" })]
    [Arguments(0.0, null, new string[0])]
    [Arguments(double.NaN, null, new string[0])]
    [Arguments(double.PositiveInfinity, null, new string[0])]
    public async Task Create_Number_ConvertsItFromInternalUnits(double number, int? decimalDigitCount, string[] conversions)
    {
        // Act
        var content = Create(CreateMember(new NumberValue { Value = number, Text = "" }) with { ReturnType = DoubleType }, decimalDigitCount);

        // Assert
        await Assert.That(content.Conversions.Select(fact => $"{fact.Name}: {fact.Text}")).IsEquivalentTo(conversions, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_RoundedConversion_HasCompleteTextOfRoundedRows()
    {
        // Act
        var content = Create(CreateMember(new NumberValue { Value = 1, Text = "1" }) with { ReturnType = DoubleType }, decimalDigitCount: 2);

        // Assert
        await Assert.That(content.Conversions.Select(fact => fact.CompleteText)).IsEquivalentTo([null, "0.09290304 m²", "0.028316846592 m³", "57.2957795130823°"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_Integer_HasNoConversions()
    {
        // Act
        var content = Create(CreateMember(new NumberValue { Value = 5, Text = "5" }) with { ReturnType = "System.Int32" });

        // Assert
        await Assert.That(content.Conversions).IsEmpty();
    }

    [Test]
    [Arguments(0L, "0 B")]
    [Arguments(1023L, "1023 B")]
    [Arguments(1024L, "1 KB")]
    [Arguments(1536L, "1.5 KB")]
    [Arguments(1048576L, "1 MB")]
    public async Task Create_CalledMember_ShowsTimeAndMemory(long bytes, string text)
    {
        // Act
        var content = Create(CreateMember(new BooleanValue { Value = true, Text = "true" }) with { ComputationMilliseconds = 1.23456, AllocatedBytes = bytes });

        // Assert
        await Assert.That(content.Performance.Select(fact => $"{fact.Name}: {fact.Text}")).IsEquivalentTo(["Time: 1.235 ms", $"Allocated size: {text}"], CollectionOrdering.Matching);
        await Assert.That(content.Facts.Select(fact => fact.Name)).IsEquivalentTo(["Value", "Declared in"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_MemberWithoutEvaluation_HasNoPerformance()
    {
        // Act
        var content = Create(CreateMember(value: null) with { State = MemberState.ArgumentsRequired });

        // Assert
        await Assert.That(content.Performance).IsEmpty();
    }

    [Test]
    public async Task Create_ChangedValue_ShowsPreviousOne()
    {
        // Arrange
        var member = CreateMember(new NumberValue { Value = 2, Text = "2" });

        // Act
        var content = DetailsContent.Create(new MemberSubject { ObjectId = "1", Member = member, Declaration = member, PreviousText = "1" }, DetailsSupplement.Empty, decimalDigitCount: null);

        // Assert
        await Assert.That(GetFacts(content)).Contains("Previous value: 1");
    }

    [Test]
    [Arguments(0, 0, 1, true)]
    [Arguments(0.6, -0.8, 0, true)]
    [Arguments(1, 1, 0, false)]
    [Arguments(0, 0, 0, false)]
    [Arguments(double.NaN, 0, 0, false)]
    public async Task Create_Vector_HasPictureOnlyForDirection(double x, double y, double z, bool hasPicture)
    {
        // Act
        var content = Create(CreateMember(new VectorValue { X = x, Y = y, Z = z, Text = "" }));

        // Assert
        await Assert.That(content.Picture is DirectionPicture).IsEqualTo(hasPicture);
    }

    [Test]
    public async Task Create_LongEnumeration_ShowsCurrentValueAmongFirst()
    {
        // Arrange
        var names = Enumerable.Range(1, 1500).Select(number => $"Option{number}").ToArray();

        // Act
        var content = Create(CreateMember(new EnumValue { Name = "Option700", Text = "Option700" }) with { Options = names });

        // Assert
        var picture = (OptionsPicture)content.Picture!;

        using (Assert.Multiple())
        {
            await Assert.That(picture.Options).Count().IsEqualTo(12);
            await Assert.That(picture.Options.Where(option => option.IsCurrent).Select(option => option.Name)).IsEquivalentTo(["Option700"]);
            await Assert.That(picture.OtherOptions).IsEqualTo("And 1,488 other values");
        }
    }

    [Test]
    public async Task Create_SeveralFlags_MarksEachOfThem()
    {
        // Act
        var content = Create(CreateMember(new EnumValue { Name = "Read, Write", Text = "Read, Write" }) with { Options = ["None", "Read", "Write"] });

        // Assert
        var picture = (OptionsPicture)content.Picture!;

        await Assert.That(picture.Options.Select(option => option.IsCurrent)).IsEquivalentTo([false, true, true], CollectionOrdering.Matching);
        await Assert.That(picture.OtherOptions).IsNull();
    }

    [Test]
    public async Task Create_BoundaryWithHole_SubtractsItsArea()
    {
        // Act
        var picture = (BoundaryPicture)Picture.Create(new RoomBoundaryPreview { Loops = [CreateSquare(10_000), CreateSquare(2_000)] }, InspectedObject, decimalDigitCount: null)!;

        // Assert
        await Assert.That(picture.SquareMeters).IsEqualTo(96).Within(1e-9);
    }

    [Test]
    [Arguments(null, "212.95 mm", new[] { "Concrete: 200.25 mm", "Gypsum: 12.7 mm", "By category: Membrane" })]
    [Arguments(0, "213 mm", new[] { "Concrete: 200 mm", "Gypsum: 13 mm", "By category: Membrane" })]
    public async Task Create_Layers_RoundsTheirThickness(int? decimalDigitCount, string expectedThickness, string[] expectedLayers)
    {
        // Arrange
        CompoundStructureLayer[] layers =
        [
            new() { Function = "Structure", Material = "Concrete", Color = "#808080", WidthMillimeters = 200.25 },
            new() { Function = "Finish1", Material = "Gypsum", Color = "#F5F5F5", WidthMillimeters = 12.7 },
            new() { Function = "Membrane", WidthMillimeters = 0 }
        ];

        var inspectedObject = CreateObject(PreviewKind.CompoundStructure);
        var supplement = new DetailsSupplement { Object = inspectedObject, Preview = new CompoundStructurePreview { Layers = layers } };
        var member = CreateMember(new ObjectValue { ObjectId = "1", Text = "CompoundStructure" });

        // Act
        LayersPicture[] pictures =
        [
            (LayersPicture)DetailsContent.Create(new ObjectSubject { Object = inspectedObject }, supplement, decimalDigitCount).Picture!,
            (LayersPicture)DetailsContent.Create(new MemberSubject { ObjectId = "1", Member = member, Declaration = member }, supplement, decimalDigitCount).Picture!
        ];

        // Assert
        foreach (var picture in pictures)
        {
            await Assert.That(picture.Thickness).IsEqualTo(expectedThickness);
            await Assert.That(picture.Layers.Select(static layer => $"{layer.Material}: {layer.Detail}")).IsEquivalentTo(expectedLayers, CollectionOrdering.Matching);
            await Assert.That(picture.Layers[2].Color).IsNull();
        }
    }

    [Test]
    public async Task Create_StructureWithoutLayers_HasNoPicture()
    {
        // Act
        var picture = Picture.Create(new CompoundStructurePreview { Layers = [] }, InspectedObject, decimalDigitCount: null);

        // Assert
        await Assert.That(picture).IsNull();
    }

    [Test]
    public async Task Create_UnreadValue_HasPlaceForEachFact()
    {
        // Act
        var content = Create(CreateMember(value: null) with { State = MemberState.Pending });

        // Assert
        await Assert.That(content.Facts.Where(fact => fact.Text is null).Select(fact => fact.Name)).IsEquivalentTo(["Value"], CollectionOrdering.Matching);
        await Assert.That(content.Performance.Where(fact => fact.Text is null).Select(fact => fact.Name)).IsEquivalentTo(["Time", "Allocated size"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_ObjectWithoutElement_ShowsDescriptionAsValue()
    {
        // Act
        var content = DetailsContent.Create(new ObjectSubject { Object = InspectedObject }, DetailsSupplement.Empty, decimalDigitCount: null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(content.Subtitle).IsEqualTo("System.Collections.Generic.List<Autodesk.Revit.DB.ElementId>");
            await Assert.That(GetFacts(content)).IsEquivalentTo(["Value: Autodesk Revit 2027"]);
        }
    }

    [Test]
    public async Task Create_ElementBeforeResponse_HasPlaceForSizeOfBox()
    {
        // Act
        var content = DetailsContent.Create(new ObjectSubject { Object = CreateElement() }, supplement: null, decimalDigitCount: null);

        // Assert
        await Assert.That(content.Facts).Contains(new Fact { Name = "Bounding box", Text = null });
    }

    [Test]
    public async Task Create_ElementWithoutBox_HasNoSizeOfBox()
    {
        // Act
        var content = DetailsContent.Create(new ObjectSubject { Object = CreateElement() }, DetailsSupplement.Empty, decimalDigitCount: null);

        // Assert
        await Assert.That(content.Facts.Select(static fact => fact.Name)).DoesNotContain("Bounding box");
    }

    [Test]
    public async Task Create_ParameterWithGuid_ShowsItUnderName()
    {
        // Arrange
        var parameter = CreateMember(new TextValue { Text = "FC-01" }) with { Kind = MemberKind.Parameter, ReturnType = "System.String", Guid = Guid.Parse("8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94") };

        // Act
        var content = Create(parameter);

        // Assert
        await Assert.That(content.Subtitle).IsEqualTo("string parameter 8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94");
    }

    [Test]
    [MethodDataSource(nameof(GetPreviews))]
    public async Task Create_ObjectWithSize_RoundsNumbers(ObjectPreview preview, PreviewKind previewKind, int? decimalDigitCount, string[] facts)
    {
        // Act
        var content = DetailsContent.Create(new ObjectSubject { Object = CreateObject(previewKind) }, new DetailsSupplement { Preview = preview }, decimalDigitCount);

        // Assert
        await Assert.That(content.Facts.Select(static fact => fact.CompleteText is null ? $"{fact.Name}: {fact.Text}" : $"{fact.Name}: {fact.Text} ({fact.CompleteText})")).IsEquivalentTo(facts, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(PreviewKind.RoomBoundary, new[] { "Area", "Segments" })]
    [Arguments(PreviewKind.Sheet, new[] { "Size", "Views" })]
    public async Task Create_ObjectWithDrawing_HasPlacesForFactsOnlyBeforeResponse(PreviewKind previewKind, string[] names)
    {
        // Arrange
        var subject = new ObjectSubject { Object = CreateObject(previewKind) };

        // Act
        var pendingContent = DetailsContent.Create(subject, supplement: null, decimalDigitCount: null);
        var failedContent = DetailsContent.Create(subject, DetailsSupplement.Empty, decimalDigitCount: null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pendingContent.Facts.Where(static fact => fact.Text is null).Select(static fact => fact.Name)).IsEquivalentTo(names, CollectionOrdering.Matching);
            await Assert.That(failedContent.Facts.Select(static fact => fact.Name).Intersect(names)).IsEmpty();
        }
    }

    private static InspectedObject CreateObject(PreviewKind previewKind)
    {
        return CreateElement() with { PreviewKind = previewKind };
    }

    private static InspectedObject CreateElement()
    {
        return InspectedObject with
        {
            Element = new ElementReference { DocumentId = "d:1", ElementId = 875211 },
            PreviewKind = PreviewKind.Shape
        };
    }

    private static DetailsContent Create(InspectedMember member, int? decimalDigitCount = null)
    {
        return DetailsContent.Create(new MemberSubject { ObjectId = "1", Member = member, Declaration = member with { State = MemberState.Pending, Value = null } }, DetailsSupplement.Empty, decimalDigitCount);
    }

    private static InspectedMember CreateMember(InspectedValue? value)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = "Value",
            DeclaringType = "Autodesk.Revit.DB.Element",
            ReturnType = "System.Object",
            CanWrite = false,
            State = MemberState.Evaluated,
            Value = value
        };
    }

    private static BoundaryLoop CreateSquare(double size)
    {
        BoundaryPoint[] corners = [CreatePoint(0, 0), CreatePoint(size, 0), CreatePoint(size, size), CreatePoint(0, size)];

        return new BoundaryLoop { Segments = corners.Zip([..corners.Skip(1), corners[0]], static (start, end) => new BoundarySegment { Points = [start, end] }).ToArray() };

        static BoundaryPoint CreatePoint(double x, double y)
        {
            return new BoundaryPoint { XMillimeters = x, YMillimeters = y };
        }
    }

    private static IEnumerable<string> GetFacts(DetailsContent content)
    {
        return content.Facts.Select(fact => $"{fact.Name}: {fact.Text}");
    }
}
