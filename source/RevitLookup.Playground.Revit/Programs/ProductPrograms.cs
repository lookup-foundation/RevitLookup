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

namespace RevitLookup.Playground.Revit.Programs;

/// <summary>
///     Finds the programs of RevitLookup beside the emulator.
/// </summary>
internal static class ProductPrograms
{
    /// <summary>
    ///     Gets the path of a program.
    /// </summary>
    /// <param name="name">The name of the folder, which is also the last part of the name of the program, for example <c>Desktop</c>.</param>
    /// <returns>The path of the executable file.</returns>
    public static string GetPath(string name)
    {
        var fileName = OperatingSystem.IsWindows() ? $"RevitLookup.{name}.exe" : $"RevitLookup.{name}";

        return Path.Combine(AppContext.BaseDirectory, name, fileName);
    }
}
