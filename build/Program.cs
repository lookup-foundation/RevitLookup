using Build.Pipeline;
using Microsoft.Extensions.Configuration;

var builder = Pipeline.CreateBuilder(args);

builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));
builder.Configuration.AddEnvironmentVariables();

builder.AddStages(args);
builder.AddStageRequirements(args);

await builder.RunAsync();
