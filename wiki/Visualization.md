RevitLookup draws the geometry of an object in the views of Revit.
For example, it shows the faces of a solid, the direction of a curve, or the axes of a point.
The details of the window also show a picture of the shape.

The following picture shows a door and its bounding box:

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/geometry-dark.png">
    <img alt="The details of a door with the picture of its bounding box and the button Show in Revit" src="images/geometry-light.png">
</picture>

## Show a shape in Revit

1. Open an object with geometry, for example a door, a `Solid`, or an `XYZ`.
2. Select **Show in Revit** below the picture in the details.

The shape remains in the views of Revit when you open another object.
You can show several shapes at the same time.
The status bar shows their number, for example **2 shapes in Revit**.

To hide one shape, select **Show in Revit** again.
To hide all shapes, select their number in the status bar and then **Hide All**.

A shape shows the geometry at the moment of the reading.
If the element changes, press F5 and show the shape again.

## Shapes

RevitLookup draws the following types of the Revit API:

| Shape            | Types                                                                   | Parts                                        | Sizes                                 |
|------------------|-------------------------------------------------------------------------|----------------------------------------------|---------------------------------------|
| **Bounding box** | `BoundingBoxXYZ`, and an element by its bounding box                    | **Surface**, **Edges**, **Axes**             | **Transparency**                      |
| **Face**         | `Face`                                                                  | **Surface**, **Mesh**, **Normal**            | **Transparency**, **Extrusion**       |
| **Mesh**         | `Mesh`                                                                  | **Surface**, **Mesh**, **Normals**           | **Transparency**, **Extrusion**       |
| **Solid**        | `Solid`                                                                 | **Faces**, **Edges**                         | **Transparency**, **Scale**           |
| **Curve**        | `Curve`, `Edge`                                                         | **Surface**, **Curve**, **Direction**        | **Transparency**, **Diameter**        |
| **Curve loop**   | `CurveLoop`                                                             | **Surface**, **Curves**, **Direction**       | **Transparency**, **Diameter**        |
| **Point**        | `XYZ`                                                                   | **Planes**, **X axis**, **Y axis**, **Z axis** | **Transparency**, **Axis length**   |

**Extrusion** moves the surface along its normal.
For example, 100 mm separates the drawn face from the wall behind it.

## Change the colors and the sizes

By default, the surfaces are blue.
To change a shape, use one of the following places:

- The button **Graphic Display Options** next to **Show in Revit**.
- The page of the shape in **Settings** > **Geometry**.

Both change the same settings.
A visible shape changes immediately.

The checkbox of a part shows or hides it.
A click on its color opens the palette.
To cancel the selection of a color, press Esc.
**Restore Defaults** returns the initial colors and sizes of the shape.

The sizes have the following ranges:

| Size             | Range       | Default                                             |
|------------------|-------------|-----------------------------------------------------|
| **Transparency** | 0–100 %     | 60 % for a bounding box, 0 % for a point, 20 % for other shapes |
| **Extrusion**    | 0–600 mm    | 0 mm                                                |
| **Scale**        | 100–400 %   | 100 %                                               |
| **Diameter**     | 5–150 mm    | 50 mm                                               |
| **Axis length**  | 50–600 mm   | 150 mm                                              |

## See also

* [Member explorer](Member-explorer) — how to open a face, an edge, or a point.
* [Settings](Settings#geometry) — the file with the colors.
