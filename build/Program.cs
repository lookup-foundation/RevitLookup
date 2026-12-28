using Build.Pipeline.Compilation;
using Build.Pipeline.Testing;

var builder = Pipeline.CreateBuilder(args);

if (args.Length == 0 || args.Contains("compile"))
{
    builder.AddModule<ResolveConfigurationsModule>();
    builder.AddModule<CompileProjectsModule>();
}

if (args.Contains("test"))
{
    builder.AddModule<TestProjectsModule>();
}

await builder.RunAsync();
