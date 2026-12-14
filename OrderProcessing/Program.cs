using OrderProcessing.Middleware;
using OrderProcessing.Services.Implementations;
using OrderProcessing.Services.Interfaces;

namespace OrderProcessing;

public class Program
{
    protected Program()
    {
    }

    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        builder.Services.AddSingleton<ILifetimeDemoService>(sp => new LifetimeDemoService());

        builder.Services.AddScoped<IOrderService, OrderService>();
        builder.Services.AddScoped<IOrderValidator, OrderValidator>();
        builder.Services.AddScoped<ILifetimeDemoService>(sp => new LifetimeDemoService());

        builder.Services.AddTransient<IPricingService, PricingService>();
        builder.Services.AddTransient<ILifetimeDemoService>(sp => new LifetimeDemoService());

        builder.Services.AddSingleton<IPricingServiceFactory, PricingServiceFactory>();

        var app = builder.Build();

        app.UseDependencyInjectionDemo();

        app.MapPost("/orders", async (string productId, int quantity, decimal unitPrice, IOrderService orderService) =>
            {
                return Results.Ok(await orderService.ProcessOrderAsync(productId, quantity, unitPrice));
            })
            .WithName("CreateOrder")
            .WithTags("Orders");

        app.MapGet("/orders", (IOrderRepository repository) => Results.Ok(repository.GetAll()))
            .WithName("GetAllOrders")
            .WithTags("Orders");

        app.MapGet("/di-demo", (IEnumerable<ILifetimeDemoService> services) =>
            {
                var instances = services.ToArray();

                var singletonService = instances[0];
                var scopedService = instances[1];
                var transientService = instances[2];

                return Results.Ok(new
                {
                    message = "Dependency Injection Lifetime Demonstration",
                    singleton =
                        new { instanceId = singletonService.InstanceId, createdAt = singletonService.CreatedAt },
                    scoped = new { instanceId = scopedService.InstanceId, createdAt = scopedService.CreatedAt },
                    transient =
                        new { instanceId = transientService.InstanceId, createdAt = transientService.CreatedAt },
                    explanation = new
                    {
                        singleton = "One instance for the entire application lifetime",
                        scoped = "One instance per HTTP request",
                        transient = "New instance every time it's requested"
                    }
                });
            })
            .WithName("DependencyInjectionDemo")
            .WithTags("DI Demo");

        app.MapGet("/factory-demo", (IPricingServiceFactory factory, decimal price, int quantity, string? serviceType) =>
                {
                    var service = factory.CreatePricingService(serviceType);
                    var total = service.CalculateTotal(price, quantity);
                    return Results.Ok(new
                    {
                        message = "Factory Pattern Demonstration",
                        serviceType = serviceType ?? "standard",
                        price,
                        quantity,
                        total,
                        explanation = serviceType == "standard"
                            ? "Standard service applies discount for quantities > 5"
                            : "Simple service calculates total without discount"
                    });
                })
            .WithName("FactoryDemo")
            .WithTags("DI Demo");

        app.Run();
    }
}
