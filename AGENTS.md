# RevitLookup

RevitLookup is a public open-source tool that shows every member of an element, a type, or a document of Revit.
The add-in reads the Revit API inside `Revit.exe`.
The window and the command line are separate processes that exchange data with the add-in through the contracts.

## Architecture

* Only `RevitLookup` and `RevitLookup.Descriptors` reference `RevitAPI.dll`. Only `RevitLookup` references `RevitAPIUI.dll`.
* No project references WPF. The exception is `RevitLookup`, for the images of the ribbon and the descriptors of its types.
* `RevitLookup.Backend` references only `RevitLookup.Contracts`. `RevitLookup.Desktop` and `RevitLookup.Cli` also reference `RevitLookup.Ipc` and `RevitLookup.ServiceDefaults`. Only `RevitLookup.Cli`, `Installer.Updater`, and the playground reference `RevitLookup.Updates`.
* Write the logic behind the contracts in `RevitLookup.Backend`. A call of the Revit API is a method of an interface in this library. `RevitLookup` and `RevitLookup.Playground.Revit.Model` implement the interface and contain no order, limit, state, or text of a result.
* Every object of the Revit API remains in the Revit process. The other processes receive names, texts, numbers, and the identifiers of open objects.
* Call the Revit API only on the Revit thread, through the single queue of the add-in.
* Never open a transaction to read a member.
* Never store a type or an object of a script after its run. A reference prevents the unload of the script.
* Implement every contract between two processes in the add-in and in the emulator. Run the same tests against both.
* The emulator has its own implementation of the interfaces of `RevitLookup.Backend`. Never compile, link, or copy a file of `RevitLookup`, `RevitLookup.Descriptors`, or `RevitLookup.Desktop` in it.
* The emulator and the product send their requests to GitHub with the same class. Only the address differs, and a release ignores the variable with the address.
* Develop the window against `RevitLookup.Playground.Revit`. Never replace a service inside `RevitLookup.Desktop` for development or for a test.
* Each value of the emulated model comes from `SampleRandom`. The exceptions are facts of the project, for example its levels.
* Export a log to the dashboard only in a development build. A release has no reference to OpenTelemetry.
* Version the contracts. A test fixes the names of their methods and fields.
* Never rename or remove a released method, field, kind, or enumeration value of the contracts, a command, or an option. Add the new one, mark the previous one with `[Obsolete("Use <new name>.")]`, and fill both. Only the next major version of the protocol removes it.
* Check for a type of the Revit API only in a descriptor, in `RevitLookup/Inspection`, or in `RevitLookup/Selection`. `RevitLookup/Inspection` finds the elements and converts the values that have their own kind in the contracts.
* Add a command of an object to `ObjectActions` in `RevitLookup.Backend`, and its call of Revit to `RevitActions` in `RevitLookup`.
* Check the condition of a command only for the object that a person selects, never for each row of a tree.
* A descriptor disables a member only if the member waits for the user, closes the document, changes the document, or invalidates the object.
* `RevitLookup.Desktop`, `RevitLookup.Cli`, and `RevitLookup.Launcher` compile with Native AOT and without warnings. Use a source generator in place of reflection.
* Print the texts of the contracts in the command line. Never format a value of Revit in `RevitLookup.Cli`.
* A command writes its data to the standard output and each message to the standard error. The exit code is 0 after a success, 1 after a failure, and 2 for a wrong command line.
* The launcher starts the command line of another release. It passes the arguments, the standard streams, and the exit code without a change and reads none of them.
* Add a command or an option in the commit that implements its behavior.
* Every type of the add-in and the descriptors compiles for every supported version of Revit.
* `RevitDescriptors` and `IDescriptorMeasurer` are the only public types of `RevitLookup.Descriptors`. Every other type is internal.
* Each C# example in the readme of `RevitLookup.Descriptors` is code of `RevitLookup.Descriptors.Sample`.

## Code

* Confirm an unfamiliar Revit or .NET API before use through the official documentation or `gh` (`gh api`, `gh search code`).
* Declare an extension method inside an `extension` block, never with a `this` parameter.
* Name a registration extension for its net effect on the container: `Add*` when something resolves after the call that did not before, `Configure*` when the call only supplies settings. Split a registration by phase, never by verb.
* The file suffix of an extension class follows the phase of the host, never the verb of the method. `*Registration.cs` contains everything that runs before `Build()`. A class with a second phase is split into a second file.
* `*Configuration.cs` names a type that configures something, for example an `IConfigureOptions<T>`, and never an extension class. `*Extensions.cs` names ordinary extension methods over a domain or framework type.
* A change of the behavior includes a TUnit test.
* A user-facing change updates `CHANGELOG.md`, the wiki, and the affected XML documentation in the same commit.

## Texts of the interface

The rules apply to every text that a person reads: the window, the settings, the emulator, the gallery, the command line, and the installer.
They follow the guidelines of JetBrains for a [short text](https://plugins.jetbrains.com/docs/intellij/writing-short.html), [help beside a setting](https://plugins.jetbrains.com/docs/intellij/inline-help-text.html), [capitalization](https://plugins.jetbrains.com/docs/intellij/capitalization.html), and [punctuation](https://plugins.jetbrains.com/docs/intellij/punctuation.html).

* Write for a person who opens the page for the first time. A text says what the thing is, what it is useful for, or what changes for this person.
* Never describe the implementation: the files, the processes, the classes, or the part that does the work.
* Never explain a familiar control, and never repeat the label, the button, or the header beside the text.
* Describe a setting only if its label doesn't explain it: the visible result, a use case, or a limitation.
* Never mention a part of the window that the person doesn't see on this page.
* Write in the present tense and in the active voice, with one idea per sentence. Don't address the person with "you".
* The description of a setting has one or two short sentences. The introduction of a page is as long as its subject needs.
* Use title case for a command, a button, and the header of a group. Use sentence case for a label, an item of a list, and a description.
* A single sentence has no final period. Each of several sentences has one.
* A message says what happened and then what to do.
* Name a common command or setting as the JetBrains IDEs do, and a concept of Revit as Revit does.
* A setting of the emulator names the real situation that it simulates, for example "Simulates a slow connection".

## Tests

* A project of the product with logic has the test project `tests/<Project>.Tests`. The projects of the playground share one, and so do the projects of the installer. The build pipeline has none.
* A test protects a rule of the product or a contract. It never repeats a value of the markup or of a project file.
* A test that doesn't require Revit runs on Linux and Windows. The tests of the add-in and of the installer run only on Windows.
* The solution and the workflow never start a test that requires Revit.

## Folders

* Name a folder by what it is **about**, never by the form of the class in it (`Services/`, `Utils/`) and never as a catch-all (`Common/`, `Core/`). The rule applies to folders, not to the suffixes of class names.
* A folder may name a role only when the role is defined in the architecture **and admits exactly one kind of member**.
* Choose the place of a file or a folder by its purpose in the whole project, not in the current task.
* Depth equals rank. A root folder is something you would name when describing what the project does; a root file is a project-wide thing with no parts.
* Group the files of one directory by purpose when they have different purposes.
* A helper with one consumer is next to its consumer and has no separate folder. A helper with two consumers moves to the nearest common parent, never to the root.
* A governing subject or a distinct technology has its own folder at its own rank, whoever consumes it. Do not collapse *subject* into *consumer*.
* The root of a capability contains its shared vocabulary, and each subfolder contains one half. Nest one capability under another only when the product already says so: same data, same route, same name.
* Co-locate what changes together: an options type, its service, and its registration are in one folder.
* One subject has one name in every project, and the entry API of a library is at its root.
* Every entry point is in one folder, split by purpose and not by feature.
* If a folder cannot be named without inventing a word, the grouping is wrong. A folder named after a type inside it does not compile from child namespaces.

## Compatibility

The new version replaces an installed one.
Never change the following identifiers:

| Identifier             | Value                                                                                                                                                  |
|------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------|
| Add-in                 | `AddInId`, `VendorId`, and `FullClassName` in [RevitLookup.addin](source/RevitLookup/RevitLookup.addin)                                                |
| Installer              | `UpgradeCodes` in [build/appsettings.json](build/appsettings.json), a separate one for each version of Revit                                           |
| Features               | `RevitLookup` and `CommandLine` in [FeatureLayout.cs](installer/Installer.Msi/Layouts/FeatureLayout.cs). An update finds the selected features by them |
| Launcher               | The component codes and the folders in [LauncherLayout.cs](installer/Installer.Msi/Layouts/LauncherLayout.cs), the same for every version of Revit     |
| Installed versions     | The registry key in [VersionLayout.cs](installer/Installer.Msi/Layouts/VersionLayout.cs). The launcher finds the command line of each version by it    |
| Files of a release     | `RevitLookup-<version>-SingleUser.msi` and `RevitLookup-<version>-MultiUser.msi`. The released version finds its update by these names                 |
| Version                | The major number is the version of Revit. `Versions` in [build/appsettings.json](build/appsettings.json) lists the last released versions              |
| Packages of WinGet     | `LookupFoundation.RevitLookup.<version of Revit>`                                                                                                      |
| Package of NuGet       | `RevitLookup.Descriptors` for every version of Revit. The major number of its version is the version of Revit                                          |
| Folder of the settings | `%AppData%\LookupFoundation\RevitLookup\<version of Revit>\Settings`                                                                                   |

## Release

* The manifest that the pipeline writes contains what changes from release to release. The installer project contains everything else.
* A step that publishes files depends on the tests, the signatures, and the release notes. A failure of one of them stops the run before the publication.
* The certificate, the passwords, and the tokens come only from the secrets of the workflow.

## Repository map

* `source/RevitLookup` — the add-in: the ribbon, the calls of the Revit API, the descriptors of `RevitAPIUI.dll`, the calls of the commands, and the geometry in the views.
* `source/RevitLookup.Backend` — the implementation of the contracts without the Revit API: the queue of the Revit thread, the open objects, the members, the parameters, the values, the commands of an object, the tree, the search, the selection, the changes, the model of the geometry, the events, the scripts, and the requests for the window.
* `source/RevitLookup.Descriptors` — the descriptors of `RevitAPI.dll` and the NuGet package with this library.
* `source/RevitLookup.Contracts` — the interfaces, the data, and the errors that the processes exchange, and their JSON.
* `source/RevitLookup.Ipc` — the connection between the processes: the named pipe, the handshake, the start of the window process, the client and the server of the background process, the registration of a Revit in it, and the settings of the MCP server.
* `source/RevitLookup.ServiceDefaults` — the folders of the settings and the logs, the environment of the build, the address of the repository, the log files, the log for the dashboard of the playground, the replacement of a file through a temporary one, and the observation of a file.
* `source/RevitLookup.Updates` — the update of RevitLookup: the client of the releases of GitHub, the check, the download, the signature of the installer, and the wait for the end of Revit.
* `source/RevitLookup.Desktop` — the window: the views, the view models, and the client of the contracts.
* `source/RevitLookup.Cli` — the command line, the background process, and the MCP server.
* `source/RevitLookup.Launcher` — the command `revitlookup`, one program for all installed versions, which starts the command line of the latest one.
* `source/RevitLookup.Playground` — the Aspire host that starts the emulators, the gallery, and each installed Revit with the add-in, and shows their logs in one dashboard.
* `source/RevitLookup.Playground.Gallery` — the gallery of LookupFoundation UI with the pages for the controls and the dialogs of the window, and the emulated Revit that starts for these pages.
* `source/RevitLookup.Playground.GitHub` — the HTTP server that replaces GitHub: the releases with their files, and the route that changes them.
* `source/RevitLookup.Playground.Revit` — the program of the emulator: the control panel and the start of the window process and the background process.
* `source/RevitLookup.Playground.Revit.Model` — the emulated Revit: the sample classes in the namespaces of the Revit API, the generated model behind them, their descriptors, and the implementation of the interfaces of the backend.
* `installer/Installer.Msi` — the features, the folders, and the dialogs of the MSI packages.
* `installer/Installer.Msi.Abstractions` — the manifest that the build pipeline writes and the installer project reads, and the names of the packages and of the custom actions.
* `installer/Installer.Msi.CustomActions` — the library that Windows Installer calls to check the open Revit and to end the processes of the installed add-in.
* `installer/Installer.Updater` — the program that installs a downloaded update after the last Revit of its version closes.
* `tests/RevitLookup.Tests` — the settings of the ribbon, and the names and the formats of a color.
* `tests/RevitLookup.Backend.Tests` — the implementation of the contracts against a fake Revit: the queue of the Revit thread, the open objects, the values, the tree, the search, the selection, the changes, the geometry in the views, the events, the scripts, the commands of an object, the identifiers, and the requests for the window.
* `tests/RevitLookup.Benchmarks` — the time that the add-in and the connection add to the calls of the members, the time that the add-in adds to the events, and the time of the tree and of the search without the calls of the Revit API.
* `tests/RevitLookup.Descriptors.Tests` — the descriptors, the values, the queue, the identifiers, and the contracts in a real Revit.
* `tests/RevitLookup.Descriptors.Sample` — the add-in that the build pipeline compiles with the package of the descriptors. The project isn't in the solution.
* `tests/RevitLookup.Contracts.Tests` — the names, the JSON, and the errors of the contracts, and the texts of an object, a path, and a search.
* `tests/RevitLookup.Ipc.Tests` — the connection, the named pipe, the restart of a process, the settings of the MCP server, and the real window process.
* `tests/RevitLookup.ServiceDefaults.Tests` — the folders of the settings and the logs, the log files, and the replacement of a file.
* `tests/RevitLookup.Updates.Tests` — the check, the download, and the installation of an update, the releases of GitHub, and the files of the update.
* `tests/RevitLookup.Cli.Tests` — the commands and the background process against the emulator, the commands with several open versions of Revit, and the real executables of the command line and the launcher.
* `tests/RevitLookup.Desktop.Tests` — the window without a display: the sections, the members of an object, the geometry, the events, the profiler, the keys, the themes, the settings, and the place of the window.
* `tests/RevitLookup.Playground.Tests` — the pages of the gallery in both themes, the folders of its emulated Revit, the routes and the settings of the emulated GitHub, and the contracts, the values, and the paths of the emulated Revit.
* `tests/RevitLookup.Testing` — the helpers of several test projects: the tests that the fake and the emulated Revit pass, the sessions, the compiled scripts, the folder of the product, the address of the dashboard, the states of an update, and the waits.
* `tests/RevitLookup.Desktop.Testing` — the window without a display for the tests and the benchmarks: the application, the threads, the recorded frames, the window process with an emulated Revit, and its requests.
* `tests/RevitLookup.Desktop.Benchmarks` — the time between a response of Revit and the next frame of the profiler, the time to scroll the tree of the large model of the emulator, and the time and the memory of a set of 300,000 objects and of its table.
* `tests/Installer.Tests` — the identity, the folders, and the features of the MSI packages, the tables and the installation of real packages on Windows, the names of the packages, the product version, and the update that the updater installs.
* `scripts` — the C# script that writes the identifiers of the Revit API for the emulated Revit.
* `build` — the build pipeline: the compilation, the tests, the packages, the signatures, and the release.

## Build and verify

* Build every project: `dotnet build`. For another version of Revit, add `-c Debug.R##`, where `R27` is Revit 2027.
* Test: `dotnet test`.
* Before a push, compile every version of Revit and run the tests: `dotnet run --project build -c Release -- compile test`.
* Create the installers, the Autodesk bundle, and the NuGet packages on Windows: `dotnet run --project build -c Release -- pack`.
