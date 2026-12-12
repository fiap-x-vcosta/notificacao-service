using Application.Abstractions.Clients;
using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Options;
using BuildingBlocks.Events;
using BuildingBlocks.Http.Correlation;
using BuildingBlocks.Messaging;
using Infrastructure.Clients;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Infrastructure.Email;
using Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var isTesting = string.Equals(
            configuration["ASPNETCORE_ENVIRONMENT"],
            "Testing",
            StringComparison.OrdinalIgnoreCase);

        var useStubEmail = configuration.GetValue("Email:UseStub", false) || isTesting;
        var hosting = configuration.GetSection(HostingOptions.SectionName).Get<HostingOptions>()
            ?? new HostingOptions();

        services.Configure<AutenticacaoOptions>(configuration.GetSection(AutenticacaoOptions.SectionName));
        services.Configure<UploadOptions>(configuration.GetSection(UploadOptions.SectionName));
        services.Configure<HostingOptions>(configuration.GetSection(HostingOptions.SectionName));
        services.Configure<EmailOptions>(options =>
        {
            configuration.GetSection(EmailOptions.SectionName).Bind(options);
            options.ApiKey = configuration[$"{EmailOptions.ApiKeySectionName}:ApiKey"] ?? options.ApiKey;
        });

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IEventLock, PostgresEventLock>();
        services.AddScoped<IInboxRepository, InboxRepository>();
        services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddHttpClient<IAutenticacaoEmailClient, AutenticacaoEmailClient>(client =>
            ConfigureBaseAddress(client, configuration[$"{AutenticacaoOptions.SectionName}:BaseUrl"]))
            .AddCorrelationIdPropagation();
        services.AddHttpClient<IUploadVideoClient, UploadVideoClient>(client =>
            ConfigureBaseAddress(client, configuration[$"{UploadOptions.SectionName}:BaseUrl"]))
            .AddCorrelationIdPropagation();

        if (useStubEmail)
        {
            services.AddSingleton<StubEmailSender>();
            services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<StubEmailSender>());
        }
        else
        {
            services.AddHttpClient<IEmailSender, SendGridEmailSender>();
        }

        services.AddBuildingBlocksMessaging(options =>
        {
            options.ProjectId = configuration["PubSub:ProjectId"] ?? "fiap-x-vcosta";
        });

        var useInMemoryPubSub = configuration.GetValue("PubSub:UseInMemory", false) || isTesting;
        if (useInMemoryPubSub)
        {
            services.RemoveAll<IPubSubTransport>();
            services.AddSingleton<InMemoryPubSubTransport>();
            services.AddSingleton<IPubSubTransport>(sp =>
            {
                var memory = sp.GetRequiredService<InMemoryPubSubTransport>();
                memory.BindSubscription(TopicIds.UploadVideoAtualizado, hosting.UploadSubscriptionId);
                memory.BindSubscription(TopicIds.ProcessamentoVideoAtualizado, hosting.ProcessamentoSubscriptionId);
                return memory;
            });
        }

        var runWorkers = configuration.GetValue("Hosting:RunWorkers", true);
        if (runWorkers)
        {
            services.AddEventSubscriptionWorker<UploadVideoAtualizadoData, UploadVideoAtualizadoConsumer>(
                hosting.UploadSubscriptionId);
            services.AddEventSubscriptionWorker<ProcessamentoVideoAtualizadoData, ProcessamentoVideoAtualizadoConsumer>(
                hosting.ProcessamentoSubscriptionId);
        }

        return services;
    }

    private static void ConfigureBaseAddress(HttpClient client, string? baseUrl)
    {
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            client.BaseAddress = new Uri(baseUrl);
        }
    }
}
