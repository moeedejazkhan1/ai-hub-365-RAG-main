using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using AIKnowledgeHub.Shared.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddSingleton<GovernanceService>();
    })
    .Build();

host.Run();