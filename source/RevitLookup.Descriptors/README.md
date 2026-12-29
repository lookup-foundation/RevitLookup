# RevitLookup.Descriptors

Describes the types of the Revit API for [LookupEngine](https://github.com/lookup-foundation/LookupEngine): names, methods with parameters, and extensions.

## Installation

GitHub Packages stores the package and requires a token to read it.

1. Add the source `https://nuget.pkg.github.com/lookup-foundation/index.json` with your token, as [Authenticating to GitHub Packages](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry#authenticating-to-github-packages) describes.
2. Add the package to the project of your add-in:

   ```xml
   <PackageReference Include="RevitLookup.Descriptors" Version="$(RevitVersion).*"/>
   ```

The major version of the package is the version of Revit.
The property `RevitVersion` is the version of Revit for which the project compiles, for example `2027`.
To include the prereleases, write `$(RevitVersion).*-*`.

## Read an element

Combine the descriptors of .NET and of the Revit API once and share the map:

```csharp
private static readonly DescriptorMap Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, RevitDescriptors.Default);
```

Pass the map and the document of the element to LookupEngine.
In the following code, `descriptors` is the map and `element` is the element that you read:

```csharp
var options = new DecomposeOptions<Document>
{
    Context = element.Document,
    Descriptors = descriptors,
    EnableExtensions = true,
    EnableRedirection = true
};

var decomposition = LookupComposer.Decompose(element, options);
```

`decomposition.Members` contains the members and the extensions of the element.
With `EnableRedirection`, an element replaces its ID in the values.

> [!IMPORTANT]
> Read the objects of Revit only on the Revit thread, for example in an external command or an external event.
> `DecomposedMember.Evaluate` also calls the Revit API.

## Show a quantity

The name of a face, an edge, a curve, or a solid is its class.
Its descriptor implements `IDescriptorMeasurer` and returns the area, the length, or the volume in the internal units of Revit.
In the following code, `units` is the result of `Document.GetUnits()`, and Revit formats the quantity:

```csharp
private static string GetText(DecomposedValue value, Units units)
{
    return value.Descriptor is IDescriptorMeasurer { Quantity: var (number, specTypeId) }
        ? $"{value.Name}, {UnitFormatUtils.Format(units, specTypeId, number, forEditing: false)}"
        : value.Name;
}
```

The text of a face is, for example, `PlanarFace, 12.5 m²`.

## Add a descriptor

A descriptor names an object and configures the members that its type declares.
The following descriptor applies the configuration of the package and adds an extension:

```csharp
internal sealed class SampleWallDescriptor : Descriptor, IDescriptorConfigurator
{
    private readonly Wall _wall;

    public SampleWallDescriptor(Wall wall)
    {
        _wall = wall;
        Name = $"{wall.WallType.FamilyName}: {wall.WallType.Name}";
    }

    public void Configure(IMemberConfigurator configuration)
    {
        if (RevitDescriptors.Default.GetDescriptor(_wall, typeof(Wall)) is IDescriptorConfigurator packageDescriptor)
        {
            packageDescriptor.Configure(configuration);
        }

        configuration.Extension("LocationLength").Register(() => (_wall.Location as LocationCurve)?.Curve.Length);
    }
}
```

Register the descriptor and pass its map last:

```csharp
private static readonly DescriptorMap SampleDescriptors = new DescriptorMapBuilder()
    .Add<Wall>(static wall => new SampleWallDescriptor(wall))
    .Build();

private static readonly DescriptorMap Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, RevitDescriptors.Default, SampleDescriptors);
```

If several maps describe the same type, the last map wins.
The descriptors of the package configure the members of the base types, for example `HostObject` and `Element`.

## Isolate the dependencies

Another add-in can load a different version of the same library.
Prepare your add-in for each version of Revit:

- **Revit 2026 and later**: set `UseRevitContext` to `False` in the `ManifestSettings` of the `.addin` file, as [Add-in Dependency Isolation](https://help.autodesk.com/view/RVT/2026/ENU/?guid=Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Add_in_Dependency_Isolation_html) describes.
- **Revit 2021–2025**: merge the package and its dependencies into the assembly of your add-in, for example with [ILRepack](https://www.nuget.org/packages/ILRepack).
