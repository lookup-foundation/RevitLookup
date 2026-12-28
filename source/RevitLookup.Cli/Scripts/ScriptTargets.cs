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

using System.Security;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Cli.Scripts;

/// <summary>
///     Creates the MSBuild file that adds the assemblies of Revit to a script.
/// </summary>
internal static class ScriptTargets
{
    /// <summary>
    ///     Creates the content of the file.
    /// </summary>
    /// <param name="references">The framework, the assemblies, and the version of the Revit.</param>
    /// <param name="dumpPath">The path of the file with the source of <c>Dump</c>.</param>
    /// <returns>The XML of the project.</returns>
    /// <remarks>The SDK imports the file before it reads the target framework. The conditions exclude the projects that the script references.</remarks>
    public static string Create(GetReferencesResult references, string dumpPath)
    {
        return $"""
                <Project>
                    <PropertyGroup Condition="'$(FileBasedProgram)' == 'true'">
                        <TargetFramework>{Escape(references.TargetFramework)}</TargetFramework>
                        <LangVersion Condition="'$(LangVersion)' == ''">latest</LangVersion>
                        <RevitVersion>{Escape(references.RevitVersion)}</RevitVersion>
                        <UseAppHost>false</UseAppHost>
                        <PublishAot>false</PublishAot>
                        <PackAsTool>false</PackAsTool>
                    </PropertyGroup>
                    <ItemGroup Condition="'$(FileBasedProgram)' == 'true'">
                        <Compile Include="{Escape(dumpPath)}" Visible="false"/>
                        {string.Join($"{Environment.NewLine}        ", references.AssemblyPaths.Select(static path => $"<Reference Include=\"{Escape(path)}\" Private=\"false\"/>"))}
                        <FrameworkReference Include="Microsoft.WindowsDesktop.App" Condition="$(TargetFramework.EndsWith('-windows'))"/>
                    </ItemGroup>
                    <!-- The packages with the prefix have one version for each version of Revit -->
                    <ItemGroup Condition="'$(FileBasedProgram)' == 'true' and '$(ManagePackageVersionsCentrally)' != 'true'">
                        <PackageReference Update="Nice3point.Revit.*">
                            <Version Condition="'%(Version)' == ''">{Escape(references.RevitVersion)}.*</Version>
                        </PackageReference>
                    </ItemGroup>
                </Project>
                """;
    }

    private static string Escape(string text)
    {
        return SecurityElement.Escape(text);
    }
}
