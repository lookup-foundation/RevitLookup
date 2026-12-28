# Contributing to RevitLookup

This guide covers issues, pull requests, and your machine: the tools, the build, and the tests.
The [readme](README.md) says what RevitLookup does and how to install it.
[AGENTS.md](AGENTS.md) states the architecture and the conventions the code follows.

Run every command from the repository root.

## Maintainers

| Maintainer                                                                                                                 | Period         |
|----------------------------------------------------------------------------------------------------------------------------|----------------|
| <img src="https://github.com/Nice3point.png" width="20"/> [Nice3point](https://github.com/Nice3point)                      | 2022 - present |
| <img src="https://github.com/jeremytammik.png" width="20"/> [Jeremy Tammik](https://github.com/jeremytammik)               | 2008 - 2022    |
| <img src="https://github.com/identicons/jimawe.png" width="20"/> [Jim Awe](https://www.linkedin.com/in/james-awe-4630a94/) | 2005 - 2008    |

Planning a significant change? Check in with the current maintainer before you open a pull request.

## Branches

RevitLookup is rewritten from scratch in the branch `architecture/469-window-outside-revit`, and this guide describes that branch.
The branch `develop` contains the released version and has its own guide.

| Change                               | Target of the pull request              |
|--------------------------------------|-----------------------------------------|
| A task of the new version            | `architecture/469-window-outside-revit` |
| A correction of the released version | `develop`                               |

The [proposal of the new version](https://github.com/lookup-foundation/RevitLookup/issues/469) describes its design and its tasks.

## Pull requests

1. Fork the repository and clone the fork.
2. Create a branch for one concern from the [target branch](#branches).
3. Push the branch and open a [draft pull request](https://github.blog/2019-02-14-introducing-draft-pull-requests/).
4. Add or update the tests for the behavior you change.
5. Link the issue that the pull request resolves.
6. Run the [checks of the workflow](#build-pipeline) before you mark the pull request ready for review.

## Prerequisites

You can build the solution and run the tests on Windows and Linux.
Neither requires Revit: the build downloads the Revit API from NuGet.

- [.NET SDK](https://dotnet.microsoft.com/download) — the build and the tests. [global.json](global.json) selects the version.
- [JetBrains Rider](https://www.jetbrains.com/rider/) or [Visual Studio](https://visualstudio.microsoft.com/) — editing and debugging.
- [The tools of Native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites) — only for [publishing the window and the command line](#native-aot).
- A GitHub account — the [package source](#package-source).
- Revit on Windows — only for [running the add-in](#running-the-add-in).

The build for Revit 2021–2024 needs no .NET Framework installation.

### Package source

GitHub Packages stores [LookupEngine](https://github.com/lookup-foundation/LookupEngine) and requires a token.

1. Create a [personal access token](https://github.com/settings/tokens/new?scopes=read:packages) with the `read:packages` scope.
2. Add the token to the package source with your GitHub user name:

   ```shell
   dotnet nuget update source lookup-foundation --username <user name> --password <token>
   ```

   On Linux and macOS, add the `--store-password-in-clear-text` option.

NuGet stores the token in the settings of your account, outside the repository.

## Repository layout

| Folder    | Contains                                                             |
|-----------|----------------------------------------------------------------------|
| `source`  | The add-in, the window, the command line, and their shared projects. |
| `tests`   | The tests and the benchmarks.                                        |
| `build`   | The build pipeline.                                                  |
| `wiki`    | The pages of the wiki.                                               |
| `brand`   | The logo and the images.                                             |
| `.github` | The workflows and the templates of the issues and the pull requests. |

The [repository map](AGENTS.md#repository-map) lists the projects.

## Building

1. Open `RevitLookup.slnx` in JetBrains Rider or Visual Studio.
2. Select the `Debug.R27` configuration.
   The number is the version of Revit: `R21` is Revit 2021, and `R27` is Revit 2027.
3. Build the solution with **Build | Build Solution**.

To build from the terminal:

```shell
dotnet build -c Debug.R27
```

A command without `-c` builds the solution for Revit 2027.
The compiler treats a warning as an error.

### Build pipeline

The [build pipeline](build/Program.cs) is the console project that the workflow runs.
Each argument adds a stage:

| Argument  | Runs                                                                                                      |
|-----------|-----------------------------------------------------------------------------------------------------------|
| `compile` | The compilation of the solution for every version of Revit. A run without arguments runs this stage.      |
| `test`    | The tests of the solution.                                                                                |

Before you request a review, run the checks of the [Compile solution](.github/workflows/Compile.yml) workflow:

```shell
dotnet run --project build -c Release -- compile test
```

The workflow runs the same command on Windows and Linux for each push.

### Native AOT

A Native AOT build reports the code that doesn't work without the JIT compiler.
To publish the window and the command line:

```shell
dotnet publish source/RevitLookup.Desktop -c Release
dotnet publish source/RevitLookup.Cli -c Release
```

The `publish` folder of each project contains a native executable for your operating system.

### Running the window without Revit

The playground is an emulated Revit with a generated model.
It starts the same window process as the add-in and exchanges data with it through the same contracts.

1. Start the `RevitLookup.Playground` project.
   From the terminal:

   ```shell
   dotnet run --project source/RevitLookup.Playground
   ```

2. Select a command on the **Commands** tab, for example **Document**.
   The playground starts the window process.
   The **Crash of the window** card then shows the identifier of the process.
3. To debug the window, attach the debugger to the process with this identifier.

You can change the state of Revit while the window runs:

| Tab      | Setting                   | Effect                                                                                                                         |
|----------|---------------------------|--------------------------------------------------------------------------------------------------------------------------------|
| Commands | Crash of the window       | Ends the window process. The next command starts it again. After the third crash within five minutes, the tab shows a message. |
| Document | Document                  | Opens or closes the document. A reopened document has another identifier.                                                      |
| Document | Selection                 | Selects the next element or deletes the selected one.                                                                          |
| Document | Command of another add-in | Changes the marks of the doors in a transaction.                                                                               |
| Document | Transactions              | Rejects each change of the document.                                                                                           |
| Document | Pick                      | Completes or cancels the pick that the window requested. The card is visible only during a pick.                               |
| Revit    | Version                   | Starts Revit again with the API and the functions of the selected version.                                                     |
| Revit    | Model                     | Starts Revit again with an empty project, an office building, or a model of 300,000 elements.                                  |
| Revit    | Theme                     | Changes the theme of Revit 2024 and later versions.                                                                            |
| Revit    | Delay                     | Delays each response.                                                                                                          |
| Revit    | Dialog, Command           | Blocks the requests of the window. A request fails after 60 seconds.                                                           |

### Running the add-in

You need Windows and an installed Revit.

1. Close Revit and uninstall the released RevitLookup of the same version of Revit: both have the same identifier.
2. Select the configuration of your Revit, for example `Debug.R27`.
3. Start the `RevitLookup` project with **Debug**.

The build copies the add-in to `%APPDATA%\Autodesk\Revit\Addins\<version of Revit>`, and the debugger starts Revit.
To remove the add-in, select **Build | Clean Solution**.

## Tests

In Rider, select **Tests | Run All Tests from Solution**.

To run the tests from the terminal:

```shell
dotnet test
```

To run the tests of one class, name the class in the filter:

```shell
dotnet test --treenode-filter "/*/*/ProjectReferenceTests/*"
```

`RevitLookup.Architecture.Tests` checks the [references between the projects](AGENTS.md#architecture).
If a project has a forbidden reference, the message of the test contains its name.
The tests read the references of every version of Revit that you compiled in the same configuration, `Debug` or `Release`.

`RevitLookup.Contracts.Tests` checks the names and the JSON of the [contracts](source/RevitLookup.Contracts) and starts the real window process.
On Windows, the tests run a second time on .NET Framework, which Revit 2021–2024 use.

`RevitLookup.Playground.Tests` checks the emulated Revit through a real client of the contracts.
A test of the window connects to the emulated Revit in the same process:

```csharp
var addin = new EmulatedAddin(2027, ModelSize.Small, TimeProvider.System, NullLogger.Instance);
using var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);
await client.InitializeAsync(cancellationToken);

addin.Revit.IsDialogOpen = true;
```

In the preceding code:

- `Connect` returns the stream of the client.
- `Revit` contains the state that the test changes.

### Benchmarks

To measure the speed of the contracts:

```shell
dotnet run --project tests/RevitLookup.Contracts.Benchmarks -c Release -- --filter "*"
```

The report of the last run is a comment above the class of the benchmark.
Replace it when you change the measured code.

## Versions of Revit

One project compiles for every version of Revit.
Write a condition only where the API of the versions differs:

```csharp
#if REVIT2024_OR_GREATER
    var id = element.Id.Value;
#else
    var id = element.Id.IntegerValue;
#endif
```

In the preceding code, `REVIT2024_OR_GREATER` is defined for Revit 2024 and each later version.
The [Revit MSBuild SDK](https://github.com/Nice3point/Revit.Build.Tasks) defines this constant and selects the target framework from the name of the configuration.

To add a version of Revit:

1. Add its `Debug.R##` and `Release.R##` configurations to `RevitLookup.slnx`, together with the mapping of each project.
2. Add the same configurations to `Configurations` in [RevitLookup.csproj](source/RevitLookup/RevitLookup.csproj) and [RevitLookup.Descriptors.csproj](source/RevitLookup.Descriptors/RevitLookup.Descriptors.csproj).
3. Add the version of `Nice3point.Revit.Toolkit` to [Directory.Packages.props](Directory.Packages.props).
4. Add the version to `RevitVersions` in [EmulatedAddin.cs](source/RevitLookup.Playground/EmulatedAddin.cs) and to `GetRevitVersions` in [RevitModules.cs](source/RevitLookup.Playground/Tools/RevitModules.cs).
5. Change `lastVersion` in [ExportRevitApi.cs](source/RevitLookup.Playground/RevitApi/ExportRevitApi.cs), compile the solution for each version of Revit, and write the API of the playground again:

   ```shell
   dotnet run source/RevitLookup.Playground/RevitApi/ExportRevitApi.cs
   ```

Edit these files as text: an IDE can change the mapping of the other configurations.

## Releases

The branch of the new version contains no workflow that publishes a release.
The [guide of the released version](https://github.com/lookup-foundation/RevitLookup/blob/develop/CONTRIBUTING.md#publishing-releases) describes the releases.

## Troubleshooting

| Symptom                                                                          | Fix                                                                                                                                         |
|----------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `A compatible .NET SDK was not found`                                            | Install the SDK version that [global.json](global.json) selects.                                                                            |
| `error NU1301` with `401 (Unauthorized)` for `nuget.pkg.github.com`              | Add your token to the [package source](#package-source).                                                                                    |
| `The target Revit version cannot be resolved` for a build or a test of a project | Run the command for the solution, or add the version to the configuration: `-c Debug.R27`.                                                  |
| A test reports a reference that you removed                                      | The files of another version of Revit are out of date. Run the [build pipeline](#build-pipeline) or delete the `obj` folder of the project. |
| `warning : Method … not found in merged type`                                    | Ignore the warning: ILRepack prints it for the add-in of Revit 2021–2026, and the merged assembly contains the method.                      |
| `warning : Method reference is used with definition return type / parameter`     | Ignore the warning: ILRepack prints it for the add-in of Revit 2021–2026.                                                                   |
