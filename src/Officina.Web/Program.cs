using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Officina.Web;
using Officina.Web.State;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Data: mock services behind interfaces. Replace AddOfficinaMockData with AddOfficinaApi (see README) to plug a real backend.
builder.Services.AddOfficinaMockData(latency: TimeSpan.FromMilliseconds(220));
builder.Services.AddOfficinaUi();

await builder.Build().RunAsync();
