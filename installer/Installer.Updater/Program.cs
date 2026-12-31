using Installer.Updater;
using RevitLookup.Contracts.Updates.Installation;

return UpdaterCommandLine.TryParse(args, out var commandLine) ? Host.Run(commandLine) : UpdateInstaller.Failure;
