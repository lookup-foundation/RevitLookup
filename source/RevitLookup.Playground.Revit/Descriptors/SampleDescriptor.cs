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

using System.Windows.Media.Imaging;
using RevitLookup.Descriptors;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Playground.Revit.Descriptors;

/// <summary>
///     Describes an object of the emulated Revit.
/// </summary>
internal class SampleDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorAnnotator, IDescriptorMeasurer, IDescriptorPreviewer
{
    private readonly string[] _aliases;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleDescriptor" /> class.
    /// </summary>
    /// <param name="name">The name in the window, or <see langword="null" /> for the text that LookupEngine selects.</param>
    /// <param name="aliases">The other names by which the search finds the object.</param>
    public SampleDescriptor(string? name = null, params string[] aliases)
    {
        _aliases = aliases;
        Name = name;
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Aliases => _aliases;

    /// <summary>
    ///     Gets or initializes the text at the end of the row in the tree.
    /// </summary>
    public string? RowText { get; init; }

    /// <summary>
    ///     Gets or initializes the function that reads the explanation of the object.
    /// </summary>
    public Func<string?>? ReadSummary { get; init; }

    /// <summary>
    ///     Gets or initializes the number in the internal units with its specification.
    /// </summary>
    public (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; init; }

    /// <summary>
    ///     Gets or initializes the function that finds the object in the picture.
    /// </summary>
    public Func<object?>? FindPreview { get; init; }

    /// <summary>
    ///     Gets or initializes the action that configures and adds the members.
    /// </summary>
    public Action<IMemberConfigurator>? ConfigureMembers { get; init; }

    /// <inheritdoc />
    string? IDescriptorAnnotator.Summary => ReadSummary?.Invoke();

    /// <inheritdoc />
    public virtual void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(IDisposable.Dispose)).Disable();
        ConfigureMembers?.Invoke(configuration);
    }

    /// <inheritdoc />
    PreviewSource? IDescriptorPreviewer.GetPreviewSource()
    {
        return FindPreview?.Invoke() switch
        {
            null => null,
            CompoundStructure structure => new CompoundStructureSource(structure),
            SpatialElement spatialElement => new BoundarySource(spatialElement),
            ViewSheet sheet => new SheetSource(sheet),
            Color color => new ColorSource(color),
            BitmapSource image => new ImageSource(image),
            var shape => new ShapeSource(shape)
        };
    }
}
