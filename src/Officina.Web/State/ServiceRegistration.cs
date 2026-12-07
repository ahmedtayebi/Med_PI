using Microsoft.Extensions.DependencyInjection;
using Officina.Core.Mock;
using Officina.Core.Services;

namespace Officina.Web.State;

public static class ServiceRegistration
{
    /// <summary>
    /// Registers the seeded mock backend behind the service interfaces.
    /// A real API client only needs to register its own implementations of the same interfaces instead.
    /// </summary>
    public static IServiceCollection AddOfficinaMockData(this IServiceCollection services, TimeSpan latency = default)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(new MockOptions { Latency = latency });
        services.AddSingleton<MockDataStore>();
        services.AddSingleton<IInventoryService, MockInventoryService>();
        services.AddSingleton<ISalesService, MockSalesService>();
        services.AddSingleton<IReimbursementService, MockReimbursementService>();
        services.AddSingleton<ISupplierService, MockSupplierService>();
        services.AddSingleton<IInsightService, MockInsightService>();
        services.AddSingleton<IActionService, MockActionService>();
        return services;
    }

    /// <summary>UI state shared across the app (language, theme, overlays, toasts).</summary>
    public static IServiceCollection AddOfficinaUi(this IServiceCollection services)
    {
        services.AddSingleton<UiState>();
        services.AddSingleton<Loc>();
        services.AddSingleton<ToastService>();
        services.AddSingleton<DrawerService>();
        services.AddSingleton<CommandBarService>();
        services.AddSingleton<ActionRunner>();
        services.AddSingleton<AnswerBuilder>();
        services.AddScoped<BrowserInterop>();
        return services;
    }
}
