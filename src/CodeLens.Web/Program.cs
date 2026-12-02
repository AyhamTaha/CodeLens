using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using CodeLens.Core.Execution;
using CodeLens.Web;
using CodeLens.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(ExecutionLimits.Default);
builder.Services.AddSingleton(RunSettings.Default);
builder.Services.AddScoped<WorkspaceController>();

await builder.Build().RunAsync();
