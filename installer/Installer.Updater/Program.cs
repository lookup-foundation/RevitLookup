using Installer.Updater;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.ServiceDefaults;

if (!UpdaterCommandLine.TryParse(args, out var commandLine))
{
    return UpdateInstaller.Failure;
}

// TODO: Write the log of the updater to a file
var logger = NullLogger.Instance;
var signatures = new AuthenticodeSignature(Environment.ProcessPath!, BuildEnvironment.IsProduction, logger);
var processes = new RevitProcesses(commandLine.RevitVersion, static () => []);

return new UpdateInstaller(commandLine, signatures, new WindowsInstaller(), processes.IsAnyOpen, logger).Run();
