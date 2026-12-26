using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Tidebreak;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<GameHost>("#app");
await builder.Build().RunAsync();
