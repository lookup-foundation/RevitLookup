using Installer.Updater;
using RevitLookup.Updates.Installation;

return UpdaterCommandLine.TryParse(args, out var commandLine) ? Host.Run(commandLine) : UpdateInstaller.Failure;
