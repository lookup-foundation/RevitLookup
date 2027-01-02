# Contributing to RevitLookup

This guide covers issues, pull requests, your machine (the tools, the build, and the tests), and the releases.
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
The tests of the add-in and of the installer run only on Windows.

- [.NET SDK](https://dotnet.microsoft.com/download) — the build and the tests. [global.json](global.json) selects the version.
- [JetBrains Rider](https://www.jetbrains.com/rider/) or [Visual Studio](https://visualstudio.microsoft.com/) — editing and debugging.
- [The tools of Native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites) — only for [publishing the native executables](#native-aot) and for [creating the installers](#installers-and-the-autodesk-bundle).
- A GitHub account — the [package source](#package-source).
- Revit on Windows — only for [running the add-in](#running-the-add-in) and for the [tests in Revit](#tests-in-revit).

The build for Revit 2021–2024 needs no .NET Framework installation.

### Package source

GitHub Packages stores [LookupEngine](https://github.com/lookup-foundation/LookupEngine) and [LookupFoundation.UI.Avalonia](https://github.com/lookup-foundation/desktop-ui-avalonia) and requires a token.

1. Create a [personal access token](https://github.com/settings/tokens/new?scopes=read:packages) with the `read:packages` scope.
2. Add the token to the package source with your GitHub user name:

   ```shell
   dotnet nuget update source lookup-foundation --username <user name> --password <token>
   ```

   On Linux and macOS, add the `--store-password-in-clear-text` option.

NuGet stores the token in the settings of your account, outside the repository.

## Repository layout

| Folder      | Contains                                                                         |
|-------------|----------------------------------------------------------------------------------|
| `source`    | The add-in, the window, the command line, and their shared projects.             |
| `tests`     | The tests and the benchmarks.                                                    |
| `installer` | The project that creates the MSI packages, its manifest, and the custom actions. |
| `scripts`   | The C# scripts that write the generated files of the repository.                 |
| `build`     | The build pipeline.                                                              |
| `wiki`      | The pages of the wiki.                                                           |
| `brand`     | The logo and the images.                                                         |
| `.github`   | The workflows and the templates of the issues and the pull requests.             |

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

| Argument  | Runs                                                                                                                                                                     |
|-----------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `compile` | The compilation of the solution for every version of Revit. A run without arguments runs this stage.                                                                     |
| `test`    | The tests of the solution.                                                                                                                                               |
| `pack`    | The compilation and the [packages](#installers-and-the-autodesk-bundle) with their tests. This stage requires Windows.                                                   |
| `publish` | The stages `test` and `pack`, the signatures, and the publication on GitHub, WinGet, and GitHub Packages. Only the [workflow of the release](#releases) runs this stage. |

Before you request a review, run the checks of the [Compile solution](.github/workflows/Compile.yml) workflow:

```shell
dotnet run --project build -c Release -- compile test
```

The workflow runs the same stages on Windows and Linux for each commit of a pull request and for each push to `develop` and `main`.
On Windows, it also runs the stage `pack` and uploads the packages to the page of the run.

### Installers and the Autodesk bundle

You need Windows and the [tools of Native AOT](#prerequisites).
The following command compiles the solution, creates the packages, and tests them:

```shell
dotnet run --project build -c Release -- pack
```

The `output` folder contains:

- `RevitLookup-<version>-SingleUser.msi` and `RevitLookup-<version>-MultiUser.msi` for each version of Revit.
- `RevitLookup.bundle.zip` with the add-in for every version of Revit.
- `packages/RevitLookup.Descriptors.<version>.nupkg` for each version of Revit.

Your packages are unsigned: the pipeline skips the signatures if the option `Signing:VaultUri` is empty.
Only the workflow of the release sets this option.

The stage creates small test packages before the real ones and reads the tables of their databases.
In the workflow, the tests also install, update, and uninstall the test packages.
On your computer, these tests are skipped and the installed products don't change.

### NuGet package of the descriptors

`RevitLookup.Descriptors` is a NuGet package for the developers of other add-ins.
The stage `pack` creates one package for each version of Revit from the library that it compiled for the add-in.
It then compiles [RevitLookup.Descriptors.Sample](tests/RevitLookup.Descriptors.Sample) with the packages for Revit 2021 and 2027.
A failed compilation stops the pipeline.

The [readme of the package](source/RevitLookup.Descriptors/README.md) shows code of the sample.
When you change an example, change the same lines of the sample.

You can also create a package and compile the sample on Linux:

1. Create the package for one version of Revit:

   ```shell
   dotnet pack source/RevitLookup.Descriptors -c Release.R27 -p:PackageVersion=2027.0.0-local.1 -o output/packages
   ```

2. Set the variable `REVITLOOKUP_TEST_PACKAGES` to the folder with the package.

   In PowerShell:

   ```powershell
   $env:REVITLOOKUP_TEST_PACKAGES = "$PWD/output/packages"
   ```

   In Bash:

   ```shell
   export REVITLOOKUP_TEST_PACKAGES="$PWD/output/packages"
   ```

3. Compile the sample:

   ```shell
   dotnet build tests/RevitLookup.Descriptors.Sample -c Release.R27
   ```

NuGet restores each version of a package once.
Increase the number in `local.1` when you create the package again.

To open the sample in Revit on Windows, add `-p:DeployAddin=true` to the last command.
Revit then shows its two commands in **Add-Ins | External Tools**.

### Native AOT

A Native AOT build reports the code that doesn't work without the JIT compiler.
To publish the window, the command line, its launcher, and the updater:

```shell
dotnet publish source/RevitLookup.Desktop -c Release
dotnet publish source/RevitLookup.Cli -c Release
dotnet publish source/RevitLookup.Launcher -c Release
dotnet publish installer/Installer.Updater -c Release
```

The `publish` folder of each project contains a native executable for your operating system.

### Running the window without Revit

The playground is an emulated Revit with a generated model.
Its classes have the names and the members of the Revit API, for example `Autodesk.Revit.DB.Wall`, and the code of the add-in reads them.
It starts the same window process as the add-in and exchanges data with it through the same contracts.

1. Start the `RevitLookup.Playground.Revit` project.
   From the terminal:

   ```shell
   dotnet run --project source/RevitLookup.Playground.Revit
   ```

2. Select a command on the **RevitLookup** tab, for example **Inspect Document**.
   The playground starts the window process.
   The **Process ID** card then shows the identifier of the process.
3. To debug the window, attach the debugger to the process with this identifier.

Every development build uses the folder `RevitLookup.Playground` and doesn't change the settings of an installed RevitLookup:

| Files    | Windows                                                  | Linux                                                    |
|----------|----------------------------------------------------------|----------------------------------------------------------|
| Settings | `%AppData%\LookupFoundation\RevitLookup.Playground`      | `~/.config/LookupFoundation/RevitLookup.Playground`      |
| Logs     | `%LocalAppData%\LookupFoundation\RevitLookup.Playground` | `~/.local/share/LookupFoundation/RevitLookup.Playground` |

To select another folder, set its name in the `ProductFolder__Name` environment variable before you start the playground, your build of the add-in, or the command line.
They find each other only if they have the same folder.
A released RevitLookup ignores this variable.
To run the emulated and the installed Revit from one place, use the [dashboard](#running-revit-from-the-dashboard).

At the first start for a version of Revit, the window takes its most recently changed settings of another version.
The files `General.json`, `Geometry.json`, and `MemberList.json` determine the time of the last change.
To check the transfer in the playground, change a setting in one version of Revit and open the window of a version without a folder.
The log of the window contains the path of the source.
If you change the theme in the playground, the window follows Revit again.

The **RevitLookup** tab has the commands of the ribbon with the same icons and texts.
The first start installs the emulated RevitLookup 1.0.0 in every version of Revit.
**About** lists the releases of the emulated server:

| Release | Notes                                                                                                                |
|---------|----------------------------------------------------------------------------------------------------------------------|
| 1.1.0   | A short list. The server publishes this release if you select it under **GitHub** on the **Updates** tab.            |
| 1.0.0   | Every Markdown element, and the tags `<br>` and `<img>`. One picture has no file at its address.                     |
| 0.9.0   | A long text with a table of seven columns, a long line of code, a type name, a path, and an address with parameters. |
| 0.8.0   | Groups with links to the issues and a picture in a list.                                                             |
| 0.7.0   | One list.                                                                                                            |
| 0.6.0   | No text.                                                                                                             |

The background process stores the releases of the last successful check.
During the next check and after a failed one, **About** shows the stored releases.

To see the page before the first response:

1. On the **Updates** tab, set **Response delay** to 10 seconds.
2. In **Release cache**, select **Clear**.

To see the page without a connection, set **Response error** to **No connection** before the second step.

To return to version 1.0.0 after an update, select it under **Installed** on the **Updates** tab, and then select **Restart Revit**.
The next check offers version 1.1.0 again.

`RevitLookup.Playground.GitHub` is the emulated server with the routes of GitHub.
The emulator sends its requests to the server with the same class as the released RevitLookup.
Without the dashboard, the server runs in the process of the emulator.
The dashboard starts it as a separate process and passes its address to each Revit in the variable `GitHub__Address`.
A released RevitLookup ignores this variable.

The **Updates** tab changes the server and the installed RevitLookup.
You can change the state of Revit while the window runs:

| Tab         | Group           | Setting                     | Effect                                                                                                                                                                                                                                                                                       |
|-------------|-----------------|-----------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| RevitLookup | Inspect         | Inspect Sample Object       | Opens an object with each kind of value, also without a document. The section **Application** has two more samples with other values for a comparison. The samples have 10, 1,000, and 10,000 items.                                                                                         |
| RevitLookup | Process         | Crash                       | Ends the window process. The next command starts it again. After the third crash within five minutes, the panel shows a message.                                                                                                                                                             |
| Documents   | Open Project    | Empty, Medium, Large        | Opens one more project of this size and makes it active. The tile shows the number of the model elements. Every project also contains levels, views, and materials. Two projects of one size have the same identifiers and different values. A project has the same values after each start. |
| Documents   | Open Documents  | Project                     | Makes the project active. **Close** closes it. `session list` marks the active document. If the active project closes, the last one in the list becomes active. A reopened project has another identifier.                                                                                   |
| Documents   | Active Document | Units                       | Selects the default metric or imperial units of Revit for the active project. A new project is metric. If **Project units** is selected in the settings of the window, the open values of this project change.                                                                               |
| Documents   | Active Document | Selection                   | Selects one wall, door, room, or level, all doors on one level, or nothing. The list offers only the elements of the project. If RevitLookup selects other elements, the list shows **Other elements**.                                                                                      |
| Documents   | Active Document | Delete selection            | Deletes the selected elements.                                                                                                                                                                                                                                                               |
| Documents   | Active Document | Renumber doors              | Another add-in changes the marks of the doors in a transaction. The event `DocumentChanged` reports the change.                                                                                                                                                                              |
| Documents   | Active Document | Undo                        | Undoes the last change of the active project. The elements of an undone deletion have the same identifiers. The next click undoes the previous change.                                                                                                                                       |
| Documents   | Active Document | Save                        | Raises the events `DocumentSaving` and `DocumentSaved`.                                                                                                                                                                                                                                      |
| Documents   | Active Document | Export                      | Raises the events `FileExporting` and `FileExported`.                                                                                                                                                                                                                                        |
| Documents   | Events          | Random events               | Raises 1 to 10,000 random events that the window records. After a restart of the playground, the events follow in the same order.                                                                                                                                                            |
| Revit       | Application     | Version                     | Starts Revit again with the functions, the events, and the identifiers of the selected version. The classes have the members of the latest version.                                                                                                                                          |
| Revit       | Application     | Restart                     | Starts Revit again. If a person selected **Install** in **About**, the update is installed before the start.                                                                                                                                                                                 |
| Revit       | Theme           | Theme                       | Selects the theme of Revit: the theme of the system, light, or dark. The panel and the window have the same theme. The change replaces the theme that is selected in the settings of the window. Before Revit 2024, the panel and the window have the theme of the system.                   |
| Revit       | Performance     | Response delay              | Delays each response, up to 1 second.                                                                                                                                                                                                                                                        |
| Revit       | Performance     | Member delay                | Selects the range, up to 1 second, in which Revit reads each property, method, and parameter. Each reading takes a random time in this range. The profiler shows these times.                                                                                                                |
| Revit       | Wait for Revit  | Open dialog, Active command | Blocks the requests of the window. After one second, the window shows the time of the waiting. A request fails after 30 seconds.                                                                                                                                                             |
| Revit       | Errors          | Reject changes              | Rolls back each transaction.                                                                                                                                                                                                                                                                 |
| Revit       | Errors          | Fail to read elements       | Reports an exception in place of the members of each element that the window opens. **Try Again** in the window reads the element again.                                                                                                                                                     |
| Revit       | Errors          | Fail to draw geometry       | Reports a failure for each shape that the window draws in the views.                                                                                                                                                                                                                         |
| Revit       | Errors          | Cancel saving               | Cancels each save. The event `DocumentSaved` has the status `Cancelled`.                                                                                                                                                                                                                     |
| Revit       | Errors          | Fail to export              | Fails each export. The event `FileExported` has the status `Failed`.                                                                                                                                                                                                                         |
| Updates     | Versions        | GitHub                      | Selects the latest release of the server. The next check finds RevitLookup 1.1.0, and the icon of the section **About** has a dot.                                                                                                                                                           |
| Updates     | Versions        | Installed                   | Replaces the installed files, as an installation by hand does. The open Revit still has the version that it loaded at its start. **Restart Revit** loads the selected one.                                                                                                                   |
| Updates     | GitHub          | Response delay              | Delays each response of the server, up to 10 seconds. A download takes the same time.                                                                                                                                                                                                        |
| Updates     | GitHub          | Response error              | Fails each request with the selected error. **No connection** closes the connection, also during a download. **Damaged file** changes only the content of a file.                                                                                                                            |
| Updates     | Installation    | Installation type           | Selects the installation for the current user or for all users, or the bundle of the Autodesk App Store. A restart of Revit applies it. **About** offers a bundle only the page of the release.                                                                                              |
| Updates     | Installation    | Installation time           | Sets the time of an installation after a restart of Revit, up to 10 seconds.                                                                                                                                                                                                                 |
| Updates     | Installation    | Installation error          | Fails the update with the selected error. **About** shows an error of the installation after a restart of Revit. After the third failed installation, **About** shows only the link to the file.                                                                                             |
| Updates     | Installation    | Release cache               | **Clear** deletes the stored releases and the downloaded file and starts the first check of a new computer.                                                                                                                                                                                  |

If a delay, an error, a dialog, or a command is on, its tab has a dot.
The header of the tab counts them, and **Reset** switches them off.
A restart of Revit closes the dialog and ends the command. The delays and the errors are still on.
The same projects open again in the same order and with the same units. Their other changes are lost.

### Checking a control in the gallery

The gallery shows the controls and the dialogs of the window on separate pages.
The examples of a page and their options show the extreme cases: a long name, an empty value, many values, or a narrow width.

1. Start the `RevitLookup.Playground.Gallery` project.
   From the terminal:

   ```shell
   dotnet run --project source/RevitLookup.Playground.Gallery
   ```

2. Open a page in the group **Project controls** or **Project windows**.
   The other groups contain the pages of LookupFoundation UI.

The gallery stores the settings of the window in a temporary folder and deletes this folder when you close the gallery.

### Running a command without Revit

The playground registers its emulated Revit for the command line in the same way as the add-in.

1. Start the `RevitLookup.Playground.Revit` project.
2. Run a command in a terminal:

   ```shell
   dotnet run --project source/RevitLookup.Cli -- session list
   dotnet run --project source/RevitLookup.Cli -- find Brick --category Walls
   ```

The first command prints the process of the playground and its document.
The second one prints the identifiers of the walls, which you can pass to `get` and `set`.

The playground and the add-in start `RevitLookup.Cli` as a background process.
It contains the registry of the open Revit processes and ends five minutes after the last connection.
Each version of Revit and each product folder have a separate background process.
By default, a development build of the command line finds the playground and your build of the add-in.
To find the Revit processes of an installed RevitLookup, set `ProductFolder__Name` to `RevitLookup`.

The command line finds the background process of each version by the name of its pipe.

### Running the launcher without Revit

The command `revitlookup` is a launcher.
It starts the command line of the latest installed version, which finds the open Revit of each version.
If this program doesn't start, the launcher prints the cause and starts the next version.
In an installed RevitLookup, the launcher finds the versions in the registry.
In a development build, the `REVITLOOKUP_VERSIONS` variable replaces them:

1. Start the `RevitLookup.Playground.Revit` project.
2. Build the command line and the launcher:

   ```shell
   dotnet build source/RevitLookup.Cli
   dotnet build source/RevitLookup.Launcher
   ```

3. Write the year and the path of the command line of each version to the variable.
   In bash:

   ```shell
   cli="$PWD/source/RevitLookup.Cli/bin/Debug/net11.0/RevitLookup.Cli"
   export REVITLOOKUP_VERSIONS="2026=$cli:2027=$cli"
   ```

   In PowerShell:

   ```powershell
   $cli = "$PWD\source\RevitLookup.Cli\bin\Debug\net11.0\RevitLookup.Cli.exe"
   $env:REVITLOOKUP_VERSIONS = "2026=$cli;2027=$cli"
   ```

4. Run a command:

   ```shell
   dotnet run --project source/RevitLookup.Launcher -- session list
   ```

The command prints the open Revit of each version.

### Running a script without Revit

The command `run` compiles a C# file with the .NET SDK and runs it inside Revit 2025 or later.
In the playground, a script reads and changes the generated model through the `EmulatedModel` class.

1. Start the `RevitLookup.Playground.Revit` project.
2. Save the following script as `check-walls.cs`:

   ```csharp
   using RevitLookup.Playground.Revit.Model.Scripts;

   var walls = EmulatedModel.GetElements("Walls");
   walls.Dump("Name", "Width");

   EmulatedModel.SetParameter(long.Parse(args[0]), "Comments", "Checked");
   ```

3. Run the script with the identifier of a wall:

   ```shell
   dotnet run --project source/RevitLookup.Cli -- run check-walls.cs -- 875267
   ```

In the preceding script:

- `Dump` prints the first 30 walls with the same paths of members as the command `get`.
- `SetParameter` changes the model in a transaction.
  The command undoes the change.
  To commit it, add `--commit` before `--`.

### Connecting an AI client without Revit

The command `mcp` starts the server for an AI client.
The client starts this command and exchanges messages with it through the standard input and output.

1. Start the `RevitLookup.Playground.Revit` project.
2. Build the command line:

   ```shell
   dotnet build source/RevitLookup.Cli
   ```

3. Add the server to a project of Claude Code, for example in bash:

   ```shell
   claude mcp add revitlookup -- "$PWD/source/RevitLookup.Cli/bin/Debug/net11.0/RevitLookup.Cli" mcp
   ```

4. Ask the client for the walls of the open model.

The client calls the tools `sessions`, `find`, `get`, `set`, and `run`.
They run the same code as the commands.
Never start the server with `dotnet run`: the messages of the build go to the standard output and break the protocol.

In an installed RevitLookup, the page **Settings | MCP Server** of the window adds the server to the clients.
It writes the full path of the launcher, which starts the server of any installed version.
If no launcher is installed, the page writes the path of the program next to the window.
In the playground, this page changes the same settings files of your account.
After a test, select **Remove Configuration** in the menu of the client.

### Running the add-in

You need Windows and an installed Revit.

1. Close Revit and uninstall the released RevitLookup of the same version of Revit: both have the same identifier.
2. Select the configuration of your Revit, for example `Debug.R27`.
3. Start the `RevitLookup` project with **Debug**.

The build copies the add-in to `%APPDATA%\Autodesk\Revit\Addins\<version of Revit>`, and the debugger starts Revit.
To remove the add-in, select **Build | Clean Solution**.

### Running Revit from the dashboard

`RevitLookup.Playground` is an [Aspire](https://aspire.dev) host.
Its dashboard starts the emulated Revit, the emulated GitHub, the gallery, and each installed Revit and shows the logs of the add-in, the window, and the background process.

1. Start the `RevitLookup.Playground` project.
   From the terminal:

   ```shell
   dotnet run --project source/RevitLookup.Playground
   ```

   The first build downloads the tools of Aspire, about 180 MB.
   The dashboard opens in the browser, and the emulated GitHub and the emulated Revit start.

2. To start an installed Revit, close every Revit of the same version and select **Start** for its resource.
   The build copies the add-in for this version, and then Revit starts.
   Start one version at a time: the builds write the same files.

3. To open the gallery, select **Start** for its resource.

The dashboard lists the following resources:

| Resource             | Starts                                                                                                                             |
|----------------------|------------------------------------------------------------------------------------------------------------------------------------|
| `github`             | The emulated GitHub with the releases, together with the dashboard. The tab **Updates** of the emulated Revit controls it.         |
| `revit`              | The [emulated Revit](#running-the-window-without-revit), after the start of `github`.                                              |
| `revit-addin-<year>` | An installed Revit from 2021 to 2027 with [your build of the add-in](#running-the-add-in). The dashboard lists it only on Windows. |
| `gallery`            | The [gallery](#checking-a-control-in-the-gallery) with the controls and the dialogs of the window.                                 |

The page **Structured logs** has a separate source for each process, for example `github`, `revit`, `revit-desktop`, and `revit-cli`.
Only a development build sends its log to the dashboard.

Every Revit from the dashboard stores the settings and the logs in the folder of a [development build](#running-the-window-without-revit).
The background process of an installed RevitLookup is separate from the one of the dashboard.

Two background processes send their requests to the real GitHub:

- A process of the same version that started before the Revit of the dashboard.
  It ends after five minutes without a request.
- A process that a command line in a separate terminal starts.

## Tests

In Rider, select **Tests | Run All Tests from Solution**.

To run the tests from the terminal:

```shell
dotnet test
```

To run the tests of one class, name the class in the filter:

```shell
dotnet test --treenode-filter "/*/*/RevitQueueTests/*"
```

The tests of the connection start the real window process.
On Linux, this process requires a display.
On a server, run the tests in a virtual display:

```shell
xvfb-run --auto-servernum dotnet test
```

On Windows, the tests of the backend, the contracts, and the connection run a second time on .NET Framework, which Revit 2021–2024 use.

Write a helper of several test projects in [RevitLookup.Testing](tests/RevitLookup.Testing).
If the helper requires the window, write it in [RevitLookup.Desktop.Testing](tests/RevitLookup.Desktop.Testing).

### Tests of the add-in

`RevitLookup.Backend.Tests` checks the [implementation of the contracts](source/RevitLookup.Backend) against a fake Revit.
A test calls `RunIdle` of the fake Revit thread to run one time slice of the requests, and it moves the clock with `FakeTimeProvider`.
The fake Revit, the emulated Revit, and a real one pass the same tests.
Their base classes are in [Revit](tests/RevitLookup.Testing/Revit), and a class with the attribute `[InheritsTests]` runs them for one implementation.

`RevitLookup.Tests` checks the logic of the add-in and the descriptors that doesn't require Revit, for example the settings of the ribbon and the names of the colors.

### Tests of the contracts

`RevitLookup.Contracts.Tests` checks the names and the JSON of the [contracts](source/RevitLookup.Contracts).

### Tests of the connection

`RevitLookup.Ipc.Tests` checks the [connection](source/RevitLookup.Ipc) between the processes and starts the real window process.

### Tests of the update

`RevitLookup.Updates.Tests` checks the [update](source/RevitLookup.Updates) without a connection to GitHub.
`TestUpdate` replaces the open Revit, the check of the signature, and the updater.

### Tests of the command line

`RevitLookup.Cli.Tests` runs the commands against the emulated Revit.
A test of the MCP server calls its tools through a real client of the protocol in the same process.
Several tests start the real executable as a command, as the background process, and as the MCP server.
The tests of the launcher start it with a working and a damaged version.

### Tests of the window

`RevitLookup.Desktop.Tests` checks the window with an emulated Revit.
Avalonia draws the window in memory, and these tests need no display.

A process has one user interface thread of Avalonia.
Select the thread of a test class by the objects that it creates:

- A class that opens a window has the attributes `[NotInParallel("headless")]` and `[TestExecutor<HeadlessTestExecutor>]`.
  These classes run one after another.
- A class that uses only view models with a connection has the attribute `[TestExecutor<SeparateThreadTestExecutor>]`.
  These classes run in parallel with all others.
- Any other class needs no attribute.

`ConnectedDesktop.StartAsync` starts the window process with an emulated Revit in the process of the test:

```csharp
using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
var window = await desktop.RequestWindowAsync(cancellationToken);
```

If a test checks a delay, pass a `FakeTimeProvider` to `StartAsync` and advance it.

### Tests of the playground

`RevitLookup.Playground.Tests` checks the gallery, the emulated GitHub, and the emulated Revit, each one in its own folder.

A test of the emulated Revit connects to it in the same process:

```csharp
using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
using var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);
await client.InitializeAsync(cancellationToken);

addin.Revit.IsDialogOpen = true;
```

In the preceding code:

- `Connect` returns the stream of the client.
- `Revit` contains the state that the test changes.

A test of the update starts the emulated GitHub on a free port and changes its settings:

```csharp
await using var server = await GitHubServer.StartAsync(cancellationToken);
server.Settings = new GitHubSettings { Error = ResponseError.Connection };

var releases = new GitHubReleases(new HttpClient { BaseAddress = server.Address });
```

### Tests in Revit

`RevitLookup.Descriptors.Tests` checks the descriptors, the values, the queue, and the contracts of the add-in in a real Revit.
You need Windows and an installed Revit with a license.
`dotnet test` for the solution doesn't start these tests.

To run them, select the configuration of your Revit:

```shell
dotnet test --project tests/RevitLookup.Descriptors.Tests -c Release.R27
```

### Benchmarks

To measure the time that the add-in and the contracts add to the calls of the Revit API:

```shell
dotnet run --project tests/RevitLookup.Benchmarks -c Release -- --filter "*"
```

To measure the time to update the profiler, to scroll the tree and the table, and to compare 300,000 objects in the window:

```shell
dotnet run --project tests/RevitLookup.Desktop.Benchmarks -c Release -- --filter "*"
```

The report of the last run is a comment above the class of the benchmark.
Replace it when you change the measured code.
Measure while no other program uses the processor.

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
2. Add the same configurations to `Configurations` in [RevitLookup.csproj](source/RevitLookup/RevitLookup.csproj), [RevitLookup.Descriptors.csproj](source/RevitLookup.Descriptors/RevitLookup.Descriptors.csproj), [RevitLookup.Tests.csproj](tests/RevitLookup.Tests/RevitLookup.Tests.csproj), [RevitLookup.Descriptors.Tests.csproj](tests/RevitLookup.Descriptors.Tests/RevitLookup.Descriptors.Tests.csproj), and [RevitLookup.Descriptors.Sample.csproj](tests/RevitLookup.Descriptors.Sample/RevitLookup.Descriptors.Sample.csproj).
3. Add the versions of `Nice3point.Revit.Toolkit` and `Nice3point.TUnit.Revit` to [Directory.Packages.props](Directory.Packages.props).
4. Add the version of the add-in to `Build:Versions` and a new GUID to `Installer:UpgradeCodes` in [build/appsettings.json](build/appsettings.json).
5. Add the version to `RevitVersions` in [EmulatedAddin.cs](source/RevitLookup.Playground.Revit.Model/EmulatedAddin.cs) and to `GetRevitVersions` in [RevitModules.cs](source/RevitLookup.Playground.Revit.Model/Modules/RevitModules.cs).
6. Change `lastVersion` in [ExportRevitIdentifiers.cs](scripts/ExportRevitIdentifiers.cs), compile the solution for each version of Revit, and write the parameters, the categories, the units, and the specifications of the playground again:

   ```shell
   dotnet run scripts/ExportRevitIdentifiers.cs
   ```

7. After the first release for this version of Revit, [register its WinGet package](.agents/skills/revitlookup-winget-publishing/SKILL.md).

Edit these files as text: an IDE can change the mapping of the other configurations.

## Releases

A release starts when you push a Git tag, and the name of the tag is the version of the release.
The first number of a version is the version of Revit:

| Tag                  | Release                                                 |
|----------------------|---------------------------------------------------------|
| `2027.1.0`           | A stable release.                                       |
| `2027.1.0-preview.1` | A prerelease. The pipeline doesn't submit it to WinGet. |

To publish a release:

1. Change the versions in `Build:Versions` of [build/appsettings.json](build/appsettings.json).
   One of them must be the version of the release.
   For a prerelease, you can omit the label.
2. Add a section with the heading `# **2027.1.0**` to [CHANGELOG.md](CHANGELOG.md).
   Its text becomes the release notes.
3. Run the [tests in Revit](#tests-in-revit) for each version of Revit that you have.
   The workflow doesn't start them, because they require a license.
4. Merge the changes into the branch `main`.
5. Create the tag on the head of `main` and push it:

   ```shell
   git fetch origin
   git tag 2027.1.0 origin/main
   git push origin 2027.1.0
   ```

The [Publish release](.github/workflows/PublishRelease.yml) workflow compiles, tests, signs, and publishes the packages.
The release on GitHub contains two installers for each version of Revit and the Autodesk bundle.
WinGet receives the installers of each registered package.
GitHub Packages receives the [package of the descriptors](#nuget-package-of-the-descriptors) for each version of Revit.

The package has the version of the add-in from `Build:Versions`.
If the tag has a label and the version of the add-in doesn't, the package receives the label of the tag:

| Tag                  | Version of the add-in for Revit 2026 | Package              |
|----------------------|--------------------------------------|----------------------|
| `2027.1.0`           | `2026.2.0`                           | `2026.2.0`           |
| `2027.1.0-preview.1` | `2026.2.0`                           | `2026.2.0-preview.1` |

GitHub Packages accepts each version once.
The pipeline skips a package whose version is already published.

The pipeline publishes nothing in the following cases:

- The commit of the tag isn't in the branch `main`.
- `Build:Versions` doesn't contain the version.
- The changelog has no section of the version.
- The compilation, a test, a signature, or a package fails.
- The release is stable, and the descriptors use a prerelease of LookupEngine.

If the publication itself fails, run the failed job again: the pipeline uploads the missing files to the same release and the missing packages to GitHub Packages.

The workflow reads the following secrets of the repository:

| Secret                                                                                                                           | Value                                                                                                            |
|----------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------|
| `AZURE_VAULT_URI`, `AZURE_VAULT_TENANT_ID`, `AZURE_VAULT_CLIENT_ID`, `AZURE_VAULT_CLIENT_SECRET`, `AZURE_VAULT_CERTIFICATE_NAME` | The address of the Azure Key Vault, the name of the certificate, and the account that signs the files.           |
| `WINGET_TOKEN`                                                                                                                   | The token of the account that submits the packages to WinGet. Without it, the pipeline publishes only on GitHub. |

## Documentation

The folder [wiki](wiki) is the source of the [wiki](https://github.com/lookup-foundation/RevitLookup/wiki) on GitHub.
The [Publish wiki](.github/workflows/PublishWiki.yml) workflow publishes it when a change of the folder arrives in the branch `main`.
Each publication overwrites the changes that somebody made on the site of the wiki.

To add a page:

1. Create the file in `wiki`, for example `wiki/Member-values.md`.
   The name of the file is the title of the page.
2. Add the page to [_Sidebar.md](wiki/_Sidebar.md).

Never rename an existing file: other sites link to the pages.

The pictures are in `wiki/images`, one for the light theme and one for the dark theme.
They show the window with the model of the playground and a size of 1200×780.
The following code adds them to a page:

```html
<picture>
    <source media="(prefers-color-scheme: dark)" srcset="images/window-member-dark.png">
    <img alt="The members of a wall" src="images/window-member-light.png">
</picture>
```

`Home.md` contains one light picture in Markdown: on the start page of the wiki, GitHub doesn't resolve the relative path in `srcset`.

## Troubleshooting

| Symptom                                                                          | Fix                                                                                                                                         |
|----------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `A compatible .NET SDK was not found`                                            | Install the SDK version that [global.json](global.json) selects.                                                                            |
| `error NU1301` with `401 (Unauthorized)` for `nuget.pkg.github.com`              | Add your token to the [package source](#package-source).                                                                                    |
| `The target Revit version cannot be resolved` for a build or a test of a project | Run the command for the solution, or add the version to the configuration: `-c Debug.R27`.                                                  |
| `error MSB3027` or `error MSB3021` for `RevitLookup.Cli.exe`                     | The background process uses the file. Close Revit and the playground, then end `RevitLookup.Cli` in the Task Manager or wait five minutes.  |
| A test reports a reference that you removed                                      | The files of another version of Revit are out of date. Run the [build pipeline](#build-pipeline) or delete the `obj` folder of the project. |
| `warning : Method … not found in merged type`                                    | Ignore the warning: ILRepack prints it for the add-in of Revit 2021–2026, and the merged assembly contains the method.                      |
| `warning : Method reference is used with definition return type / parameter`     | Ignore the warning: ILRepack prints it for the add-in of Revit 2021–2026.                                                                   |
