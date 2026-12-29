The section **Modules** lists the assemblies that Revit loaded, together with their versions and paths.
Use it to find the version of a library that your add-in works with.
To open the section, press Ctrl+4.

<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/modules-dark.png">
    <img alt="The table of the loaded assemblies and the details of one of them" src="images/modules-light.png">
</picture>

## Columns

| Column           | Contents                                                                                            |
|------------------|-----------------------------------------------------------------------------------------------------|
| **Name**         | The name of the assembly.                                                                           |
| **Version**      | The version of the assembly.                                                                        |
| **Load context** | The `AssemblyLoadContext` of the assembly. In Revit 2021–2024, the column **Domain** replaces it.   |
| **Order**        | The position in the order of the loading.                                                           |
| **Path**         | The file, or **Loaded from memory** for an assembly without a file.                                 |

The search finds a part of the name, the version, or the path.
In Revit 2025 and later, the list **All load contexts** shows the assemblies of one context.

## Find a version conflict

Two add-ins can load different versions of the same library:

1. Enter the name of the library in the search, for example `CommunityToolkit.Mvvm`.
2. Select a row.
3. Compare the versions in the list **In other load contexts** of the details.
   In Revit 2021–2024, the list has the name **Other copies in the domain**.

A click on a copy opens its row.
**Open Folder** shows the file of the assembly in the file explorer.

## See also

* [Revit session](Revit-session) — the objects of the application.
* [About AssemblyLoadContext](https://learn.microsoft.com/dotnet/core/dependency-loading/understanding-assemblyloadcontext) — how .NET separates the assemblies.
