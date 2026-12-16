using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using Taduli.Client.Features.DemoData;
using Taduli.Client.Features.Workspaces;
using Taduli.SharedKernel.DemoData;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Lists;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();

builder.Services.AddFluentUIComponents();

var hostBaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = hostBaseAddress });
builder.Services.AddScoped<IDemoDataService, ClientDemoDataService>();
builder.Services.AddScoped<IWorkspaceDataService, ClientWorkspaceDataService>();
builder.Services.AddScoped<ListCatalog>();

var host = builder.Build();

await host.RunAsync();
