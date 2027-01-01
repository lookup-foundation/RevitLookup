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
using Avalonia;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Serialization;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using XYZ = Autodesk.Revit.DB.XYZ;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

internal sealed class DetailsContentFactoryTests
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

    private const string DoubleType = "System.Double";

    public static IEnumerable<Func<(InspectedValue Value, string[] NamedValues)>> GetValues()
    {
        yield return () => (new BooleanValue { Value = true, Text = "true" }, ["Value: true"]);
        yield return () => (new QuantityValue { Value = 200, Unit = "mm", InternalValue = 0.65616797900262469, Text = "200 mm" }, ["Value: 200 mm", "Internal units: 0.6561679790026247"]);
        yield return () => (new ColorValue { Hex = "#FF0000", Text = "#FF0000" }, ["HEX: #FF0000", "RGB: 255, 0, 0", "HSL: 0°, 100 %, 50 %"]);
        yield return () => (new ColorValue { Hex = "#80FF0000", Text = "#80FF0000" }, ["HEX: #80FF0000", "RGB: 255, 0, 0", "HSL: 0°, 100 %, 50 %"]);
        yield return () => (new FileValue { Path = @"C:\Models\Office.rvt", Text = @"C:\Models\Office.rvt" }, ["Name: Office.rvt", @"Folder: C:\Models\"]);
        yield return () => (new ForgeTypeIdValue { Id = "autodesk.unit.unit:millimeters-1.0.1", Label = "Millimeters", Text = "Millimeters" }, ["Label: Millimeters", "TypeId: autodesk.unit.unit:millimeters-1.0.1"]);
        yield return () => (new ImageValue { ObjectId = "1", WidthPixels = 128, HeightPixels = 96, Text = "128 × 96" }, ["Size: 128 × 96 px"]);
        yield return () => (new CollectionValue { ObjectId = "1", ItemCount = 4, FirstItems = ["A", "B", "C"], Text = "4 items" }, ["Value: 4 items", "Contains: A, B, C, …"]);
        yield return () => (new CollectionValue { ObjectId = "1", ItemCount = 2, FirstItems = ["A", "B"], Text = "2 items" }, ["Value: 2 items", "Contains: A, B"]);
        yield return () => (new CollectionValue { ObjectId = "1", ItemCount = 0, FirstItems = [], Text = "0 items" }, ["Value: 0 items"]);
        yield return () => (new TextValue { Text = new string('a', 60) }, [$"Value: {new string('a', 60)}"]);
        yield return () => (new TextValue { Text = new string('a', 61) }, ["Length: 61 characters"]);
        yield return () => (new TextValue { Text = new string('a', 1000), Length = 12_345 }, ["Length: 12,345 characters"]);
        yield return () => (new VoidValue { Text = string.Empty }, []);
    }

    public static IEnumerable<Func<(VectorValue Point, int? DecimalDigitCount, string[] Coordinates)>> GetPoints()
    {
        yield return static () => (CreateVector(x: 100, y: -9.6875, z: 0, ProjectUnits.Metric), 0, ["30480 mm", "-2953 mm", "0 mm"]);
        yield return static () => (CreateVector(x: 100, y: -9.6875, z: 0, ProjectUnits.Metric), null, ["30480 mm", "-2952.75 mm", "0 mm"]);
        yield return static () => (CreateVector(x: 100, y: -9.6875, z: 0, ProjectUnits.Imperial), 0, ["100' - 0\"", "-9' - 8 1/4\"", "0' - 0\""]);
    }

    public static IEnumerable<Func<(ObjectPreview Preview, PreviewKind Kind, int? DecimalDigitCount, string[] NamedValues)>> GetPreviews()
    {
        yield return static () => (CreateBox(ProjectUnits.Metric), PreviewKind.Shape, null, ["Bounding box: 900.3 × 200.25 × 2100 mm"]);
        yield return static () => (CreateBox(ProjectUnits.Metric), PreviewKind.Shape, 0, ["Bounding box: 900 × 200 × 2100 mm (900.3 × 200.25 × 2100 mm)"]);
        yield return static () => (CreateBox(ProjectUnits.Imperial), PreviewKind.Shape, 0, ["Bounding box: 2' - 11 7/16\" × 0' - 7 7/8\" × 6' - 10 11/16\""]);
        yield return static () => (CreateRoom(ProjectUnits.Metric), PreviewKind.RoomBoundary, null, ["Area: 47.641234 m²", "Segments: 4"]);
        yield return static () => (CreateRoom(ProjectUnits.Metric), PreviewKind.RoomBoundary, 2, ["Area: 47.64 m² (47.641234 m²)", "Segments: 4"]);
        yield return static () => (CreateRoom(ProjectUnits.Imperial), PreviewKind.RoomBoundary, 2, ["Area: 512.81 SF (512.805974917505 SF)", "Segments: 4"]);
        yield return static () => (CreateSheet(ProjectUnits.Metric), PreviewKind.Sheet, null, ["Size: 279.4 × 215.875 mm", "Views: 1"]);
        yield return static () => (CreateSheet(ProjectUnits.Metric), PreviewKind.Sheet, 2, ["Size: 279.4 × 215.88 mm (279.4 × 215.875 mm)", "Views: 1"]);
        yield return static () => (CreateSheet(ProjectUnits.Imperial), PreviewKind.Sheet, 2, ["Size: 0' - 11\" × 0' - 8 1/2\"", "Views: 1"]);
    }

    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task Create_Value_ContainsValuesOfItsKind(InspectedValue value, string[] namedValues)
    {
        // Act
        var content = Create(CreateMember(value));

        // Assert
        await Assert.That(FormatValues(content).Where(namedValue => !namedValue.StartsWith("Declared in"))).IsEquivalentTo(namedValues, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(QuantityUnitSystem.Metric, null, new[] { "Length: 304.8 mm", "Area: 0.09290304 m²", "Volume: 0.028316846592 m³", "Angle: 57.2957795130823°" })]
    [Arguments(QuantityUnitSystem.Metric, 3, new[] { "Length: 304.8 mm", "Area: 0.093 m² (0.09290304 m²)", "Volume: 0.028 m³ (0.028316846592 m³)", "Angle: 57.296° (57.2957795130823°)" })]
    [Arguments(QuantityUnitSystem.Imperial, 3, new[] { "Length: 1' - 0\"", "Area: 1 SF", "Volume: 1 CF", "Angle: 57.296° (57.2957795130823°)" })]
    public async Task Create_Number_ShowsItsMeanings(QuantityUnitSystem unitSystem, int? decimalDigitCount, string[] conversions)
    {
        // Arrange
        var units = ProjectUnits.Get(unitSystem);
        var additionalDetails = new AdditionalDetails
        {
            Conversions = new ConvertNumberResult
            {
                Length = units.Convert(new SampleQuantity(1, QuantityKind.Length)),
                Area = units.Convert(new SampleQuantity(1, QuantityKind.Area)),
                Volume = units.Convert(new SampleQuantity(1, QuantityKind.Volume)),
                Angle = units.Convert(new SampleQuantity(1, QuantityKind.Angle))
            }
        };

        // Act
        var content = new DetailsContentFactory(additionalDetails, new NumberFormat(decimalDigitCount)).Create(CreateNumber(1, DoubleType));

        // Assert
        await Assert.That(content.Conversions.Select(FormatRounded)).IsEquivalentTo(conversions, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(QuantityUnitSystem.Metric, null, "Length: 30480, -2952.75, 0 mm")]
    [Arguments(QuantityUnitSystem.Metric, 1, "Length: 30480, -2952.8, 0 mm (30480, -2952.75, 0 mm)")]
    [Arguments(QuantityUnitSystem.Imperial, 1, "Length: 100' - 0\", -9' - 8 1/4\", 0' - 0\"")]
    public async Task Create_Point_ShowsItsLengthsBeforeResponse(QuantityUnitSystem unitSystem, int? decimalDigitCount, string length)
    {
        // Arrange
        var subject = CreateSubject(CreateVector(x: 100, y: -9.6875, z: 0, ProjectUnits.Get(unitSystem)));

        // Act
        var content = new DetailsContentFactory(additionalDetails: null, new NumberFormat(decimalDigitCount)).Create(subject);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(subject.HasUnreadData).IsFalse();
            await Assert.That(content.Conversions.Select(FormatRounded)).IsEquivalentTo([length]);
            await Assert.That(FormatValues(content)).Contains(decimalDigitCount is null ? "Value: 100, -9.6875, 0" : "Value: 100, -9.7, 0");
        }
    }

    [Test]
    [Arguments(0.6, -0.8, 0)]
    [Arguments(0, 0, 1)]
    public async Task Create_Direction_HasNoLengths(double x, double y, double z)
    {
        // Act
        var content = Create(CreateMember(CreateVector(x, y, z, ProjectUnits.Metric)));

        // Assert
        await Assert.That(content.Conversions).IsEmpty();
    }

    [Test]
    public async Task Create_NumberBeforeResponse_HasPlacesForItsMeanings()
    {
        // Act
        var pendingContent = new DetailsContentFactory(additionalDetails: null, NumberFormat.AllDigits).Create(CreateNumber(1, DoubleType));
        var failedContent = new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(CreateNumber(1, DoubleType));

        // Assert
        await Assert.That(pendingContent.Conversions.Select(static namedValue => (namedValue.Name, namedValue.Text))).IsEquivalentTo([("Length", null), ("Area", null), ("Volume", null), ("Angle", (string?)null)], CollectionOrdering.Matching);
        await Assert.That(failedContent.Conversions).IsEmpty();
    }

    [Test]
    [Arguments(0.0, DoubleType)]
    [Arguments(double.NaN, DoubleType)]
    [Arguments(double.PositiveInfinity, DoubleType)]
    [Arguments(5.0, "System.Int32")]
    public async Task HasUnreadData_NumberWithoutOtherMeanings_IsFalse(double number, string type)
    {
        // Arrange
        var subject = CreateNumber(number, type);

        // Act
        var content = new DetailsContentFactory(additionalDetails: null, NumberFormat.AllDigits).Create(subject);

        // Assert
        await Assert.That(subject.HasUnreadData).IsFalse();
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
        await Assert.That(content.Performance.Select(namedValue => $"{namedValue.Name}: {namedValue.Text}")).IsEquivalentTo(["Time: 1.23 ms", $"Allocated size: {text}"], CollectionOrdering.Matching);
        await Assert.That(content.Values.Select(namedValue => namedValue.Name)).IsEquivalentTo(["Value", "Declared in"], CollectionOrdering.Matching);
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
        var content = new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(new MemberSubject { ObjectId = "1", Member = member, Declaration = member, PreviousText = "1" });

        // Assert
        await Assert.That(FormatValues(content)).Contains("Previous value: 1");
    }

    [Test]
    [Arguments(0, 0, 1, typeof(DirectionPicture))]
    [Arguments(0.6, -0.8, 0, typeof(DirectionPicture))]
    [Arguments(1, 1, 0, typeof(PointPicture))]
    [Arguments(0, 0, 1.000001, typeof(PointPicture))]
    [Arguments(0, 0, 0, typeof(PointPicture))]
    public async Task Create_Vector_HasPictureOfDirectionOnlyForLengthOne(double x, double y, double z, Type expectedPicture)
    {
        // Act
        var content = Create(CreateMember(CreateVector(x, y, z, ProjectUnits.Metric)));

        // Assert
        await Assert.That(content.Picture!.GetType()).IsEqualTo(expectedPicture);
    }

    [Test]
    public async Task Create_VectorWithoutNumber_HasNoPicture()
    {
        // Act
        var content = Create(CreateMember(new VectorValue { X = double.NaN, Y = 0, Z = 0, Text = "NaN, 0, 0" }));

        // Assert
        await Assert.That(content.Picture).IsNull();
    }

    [Test]
    [MethodDataSource(nameof(GetPoints))]
    public async Task Create_Point_HasRoundedCoordinatesInUnitsOfValue(VectorValue point, int? decimalDigitCount, string[] expectedCoordinates)
    {
        // Act
        var content = new DetailsContentFactory(AdditionalDetails.Empty, new NumberFormat(decimalDigitCount)).Create(CreateSubject(point));

        // Assert
        var picture = (PointPicture)content.Picture!;

        await Assert.That([picture.XText, picture.YText, picture.ZText]).IsEquivalentTo(expectedCoordinates, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_ItemWithPoint_RoundsPictureAndValue()
    {
        // Arrange
        var item = InspectedObject with { Value = CreateVector(x: 100, y: -9.6875, z: 0, ProjectUnits.Metric) };

        // Act
        var content = new DetailsContentFactory(AdditionalDetails.Empty, new NumberFormat(1)).Create(new ObjectSubject { Object = item, ItemName = "[0]" });

        // Assert
        await Assert.That(((PointPicture)content.Picture!).YText).IsEqualTo("-2952.8 mm");
        await Assert.That(content.Values.Select(FormatRounded)).Contains("Value: 100, -9.7, 0 (100, -9.6875, 0)");
    }

    [Test]
    public async Task Create_CoordinateWithinTolerance_HasPlaceOfZero()
    {
        // Act
        var content = Create(CreateMember(CreateVector(x: 30, y: 6.1e-17, z: -1e-8, ProjectUnits.Metric)));

        // Assert
        await Assert.That(((PointPicture)content.Picture!).Point).IsEqualTo(new Vector3D(30, 0, -1e-8));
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
    [Arguments(QuantityUnitSystem.Metric, null, "212.95 mm", new[] { "Concrete: 200.25 mm", "Gypsum: 12.7 mm", "By category: Membrane" })]
    [Arguments(QuantityUnitSystem.Metric, 0, "213 mm", new[] { "Concrete: 200 mm", "Gypsum: 13 mm", "By category: Membrane" })]
    [Arguments(QuantityUnitSystem.Imperial, 0, "0' - 8 3/8\"", new[] { "Concrete: 0' - 7 7/8\"", "Gypsum: 0' - 0 1/2\"", "By category: Membrane" })]
    public async Task Create_Layers_RoundsTheirThickness(QuantityUnitSystem unitSystem, int? decimalDigitCount, string expectedThickness, string[] expectedLayers)
    {
        // Arrange
        var units = ProjectUnits.Get(unitSystem);
        CompoundStructureLayer[] layers =
        [
            new() { Function = "Structure", Material = "Concrete", Color = "#808080", WidthMillimeters = 200.25, Width = units.Convert(SampleQuantity.FromMillimeters(200.25)) },
            new() { Function = "Finish1", Material = "Gypsum", Color = "#F5F5F5", WidthMillimeters = 12.7, Width = units.Convert(SampleQuantity.FromMillimeters(12.7)) },
            new() { Function = "Membrane", WidthMillimeters = 0, Width = units.Convert(SampleQuantity.FromMillimeters(0)) }
        ];

        var inspectedObject = CreateObject(PreviewKind.CompoundStructure);
        var additionalDetails = new AdditionalDetails { Object = inspectedObject, Preview = new CompoundStructurePreview { Layers = layers, Width = units.Convert(SampleQuantity.FromMillimeters(212.95)) } };
        var member = CreateMember(new ObjectValue { ObjectId = "1", Text = "CompoundStructure" });
        var factory = new DetailsContentFactory(additionalDetails, new NumberFormat(decimalDigitCount));

        // Act
        LayersPicture[] pictures =
        [
            (LayersPicture)factory.Create(new ObjectSubject { Object = inspectedObject }).Picture!,
            (LayersPicture)factory.Create(new MemberSubject { ObjectId = "1", Member = member, Declaration = member }).Picture!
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
        var picture = Picture.Create(new CompoundStructurePreview { Layers = [], Width = ProjectUnits.Metric.Convert(SampleQuantity.FromMillimeters(0)) }, InspectedObject, NumberFormat.AllDigits);

        // Assert
        await Assert.That(picture).IsNull();
    }

    [Test]
    public async Task Create_UnreadValue_HasPlaceForEachFact()
    {
        // Act
        var content = Create(CreateMember(value: null) with { State = MemberState.Pending });

        // Assert
        await Assert.That(content.Values.Where(namedValue => namedValue.Text is null).Select(namedValue => namedValue.Name)).IsEquivalentTo(["Value"], CollectionOrdering.Matching);
        await Assert.That(content.Performance.Where(namedValue => namedValue.Text is null).Select(namedValue => namedValue.Name)).IsEquivalentTo(["Time", "Allocated size"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_ObjectWithoutElement_ShowsDescriptionAsValue()
    {
        // Act
        var content = new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(new ObjectSubject { Object = InspectedObject });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(content.Subtitle).IsEqualTo("System.Collections.Generic.List<Autodesk.Revit.DB.ElementId>");
            await Assert.That(FormatValues(content)).IsEquivalentTo(["Value: Autodesk Revit 2027"]);
        }
    }

    [Test]
    public async Task Create_TextWithQuantity_RoundsNumberAndHasCompleteText()
    {
        // Arrange
        var area = new QuantityValue { Value = 12.4567, Unit = "m²", InternalValue = 134.08, Text = "12.4567 m²" };
        var factory = new DetailsContentFactory(AdditionalDetails.Empty, new NumberFormat(2));

        // Act
        var faceContent = factory.Create(new ObjectSubject { Object = InspectedObject with { Description = "PlanarFace, 12.4567 m²", Value = new ObjectValue { ObjectId = "1", Text = "PlanarFace, 12.4567 m²", Quantity = area } } });
        var listContent = factory.Create(CreateSubject(new CollectionValue { ObjectId = "1", ItemCount = 1, FirstItems = ["PlanarFace, 12.4567 m²"], FirstQuantities = [area], Text = "1 item" }));

        // Assert
        await Assert.That(faceContent.Values.Select(FormatRounded)).Contains("Value: PlanarFace, 12.46 m² (PlanarFace, 12.4567 m²)");
        await Assert.That(listContent.Values.Select(FormatRounded)).Contains("Contains: PlanarFace, 12.46 m² (PlanarFace, 12.4567 m²)");
    }

    [Test]
    public async Task Create_ElementBeforeResponse_HasPlaceForSizeOfBox()
    {
        // Act
        var content = new DetailsContentFactory(additionalDetails: null, NumberFormat.AllDigits).Create(new ObjectSubject { Object = CreateElement() });

        // Assert
        await Assert.That(content.Values).Contains(new NamedValue { Name = "Bounding box", Text = null });
    }

    [Test]
    public async Task Create_ElementWithoutBox_HasNoSizeOfBox()
    {
        // Act
        var content = new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(new ObjectSubject { Object = CreateElement() });

        // Assert
        await Assert.That(content.Values.Select(static namedValue => namedValue.Name)).DoesNotContain("Bounding box");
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
    public async Task Create_ObjectWithSize_RoundsNumbers(ObjectPreview preview, PreviewKind previewKind, int? decimalDigitCount, string[] namedValues)
    {
        // Act
        var content = new DetailsContentFactory(new AdditionalDetails { Preview = preview }, new NumberFormat(decimalDigitCount)).Create(new ObjectSubject { Object = CreateObject(previewKind) });

        // Assert
        await Assert.That(content.Values.Select(FormatRounded)).IsEquivalentTo(namedValues, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Create_PreviewOfUnknownKind_HasNoPicture()
    {
        // Arrange
        var subject = new ObjectSubject { Object = CreateObject(PreviewKind.Shape) };
        var preview = JsonSerializer.Deserialize("""{"kind":"hologram","projector":3}""", ContractJsonContext.Default.ObjectPreview);

        // Act
        var content = new DetailsContentFactory(new AdditionalDetails { Preview = preview }, NumberFormat.AllDigits).Create(subject);

        // Assert
        var contentWithoutPreview = new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(subject);

        using (Assert.Multiple())
        {
            await Assert.That(content.Picture).IsNull();
            await Assert.That(FormatValues(content)).IsEquivalentTo(FormatValues(contentWithoutPreview), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(PreviewKind.RoomBoundary, new[] { "Area", "Segments" })]
    [Arguments(PreviewKind.Sheet, new[] { "Size", "Views" })]
    public async Task Create_ObjectWithDrawing_HasPlacesForFactsOnlyBeforeResponse(PreviewKind previewKind, string[] names)
    {
        // Arrange
        var subject = new ObjectSubject { Object = CreateObject(previewKind) };

        // Act
        var pendingContent = new DetailsContentFactory(additionalDetails: null, NumberFormat.AllDigits).Create(subject);
        var failedContent = new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(subject);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pendingContent.Values.Where(static namedValue => namedValue.Text is null).Select(static namedValue => namedValue.Name)).IsEquivalentTo(names, CollectionOrdering.Matching);
            await Assert.That(failedContent.Values.Select(static namedValue => namedValue.Name).Intersect(names)).IsEmpty();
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

    private static DetailsContent Create(InspectedMember member)
    {
        return new DetailsContentFactory(AdditionalDetails.Empty, NumberFormat.AllDigits).Create(new MemberSubject { ObjectId = "1", Member = member, Declaration = member with { State = MemberState.Pending, Value = null } });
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

    private static MemberSubject CreateNumber(double number, string type)
    {
        var member = CreateMember(new NumberValue { Value = number, Text = string.Empty }) with { ReturnType = type };

        return new MemberSubject { ObjectId = "1", Member = member, Declaration = member };
    }

    private static MemberSubject CreateSubject(InspectedValue value)
    {
        return new MemberSubject { ObjectId = "1", Member = CreateMember(value), Declaration = CreateMember(value) };
    }

    private static VectorValue CreateVector(double x, double y, double z, ProjectUnits units)
    {
        return new VectorValue { X = x, Y = y, Z = z, Text = $"{x}, {y}, {z}", Quantities = units.Convert(new XYZ(x, y, z)) };
    }

    private static ShapePreview CreateBox(ProjectUnits units)
    {
        return new ShapePreview
        {
            ShapeKind = ShapeKind.BoundingBox,
            DocumentId = "d:1",
            Path = "875211",
            Points = [new ShapePoint { XMillimeters = 0, YMillimeters = 0, ZMillimeters = 0 }, new ShapePoint { XMillimeters = 900.3, YMillimeters = 200.25, ZMillimeters = 2100 }],
            Triangles = [],
            Lines = [],
            Size = [units.Convert(SampleQuantity.FromMillimeters(900.3)), units.Convert(SampleQuantity.FromMillimeters(200.25)), units.Convert(SampleQuantity.FromMillimeters(2100))]
        };
    }

    private static RoomBoundaryPreview CreateRoom(ProjectUnits units)
    {
        return new RoomBoundaryPreview { Loops = [CreateSquare(7000)], Area = units.Convert(SampleQuantity.FromSquareMeters(47.641234)) };
    }

    private static SheetPreview CreateSheet(ProjectUnits units)
    {
        return new SheetPreview
        {
            WidthMillimeters = 279.4,
            HeightMillimeters = 215.875,
            Width = units.Convert(SampleQuantity.FromMillimeters(279.4)),
            Height = units.Convert(SampleQuantity.FromMillimeters(215.875)),
            Viewports = [new SheetViewport { Name = "Level 1", XMillimeters = 10, YMillimeters = 10, WidthMillimeters = 100, HeightMillimeters = 100 }]
        };
    }

    private static string FormatRounded(NamedValue namedValue)
    {
        return namedValue.CompleteText is null ? $"{namedValue.Name}: {namedValue.Text}" : $"{namedValue.Name}: {namedValue.Text} ({namedValue.CompleteText})";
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

    private static IEnumerable<string> FormatValues(DetailsContent content)
    {
        return content.Values.Select(namedValue => $"{namedValue.Name}: {namedValue.Text}");
    }
}
