using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Ai;
using SupportDesk.Infrastructure.Ai;
using SupportDesk.Infrastructure.BackgroundJobs;
using SupportDesk.Infrastructure.Persistence;
using SupportDesk.Infrastructure.Persistence.Repositories;
using SupportDesk.Infrastructure.Security;

namespace SupportDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ---------- Options (each bound once, shared as singletons) ----------
        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(s => Encoding.UTF8.GetByteCount(s.SecretKey) >= 32, "Jwt:SecretKey must be at least 32 characters.")
            .ValidateOnStart();

        services.Configure<ChatSettings>(configuration.GetSection(ChatSettings.SectionName));
        services.PostConfigure<ChatSettings>(AssistantInstructionsLoader.Load);
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));

        // ---------- Persistence ----------
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<AppDbContext>(o =>
            o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3)));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ---------- Security ----------
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        // ---------- AI provider (chosen in appsettings: "Ai:Provider") ----------
        services.AddAiProvider(configuration);

        // ---------- Background AI replies ----------
        services.AddSingleton<IAiReplyQueue, AiReplyQueue>();
        services.AddHostedService<AiReplyWorker>();

        return services;
    }

    /// <summary>
    /// Registers ONE IAiChatClient implementation based on "Ai:Provider":
    ///   "Ollama"           -> local model through Ollama (no internet, free, slower on weak PCs)
    ///   "OpenAiCompatible" -> online model (Gemini / Groq / OpenAI) through the OpenAI Chat Completions API
    /// The rest of the application only knows IAiChatClient, so switching needs no code change.
    /// </summary>
    private static IServiceCollection AddAiProvider(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Ai:Provider"] ?? "Ollama";

        if (provider.Equals("OpenAiCompatible", StringComparison.OrdinalIgnoreCase))
        {
            services.AddOptions<OpenAiCompatibleOptions>()
                .Bind(configuration.GetSection(OpenAiCompatibleOptions.SectionName))
                .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "OpenAiCompatible:BaseUrl must be an absolute URL.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "OpenAiCompatible:Model is required.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                    "OpenAiCompatible:ApiKey is missing. Run: dotnet user-secrets set \"OpenAiCompatible:ApiKey\" \"<your key>\" --project src/SupportDesk.Api")
                .ValidateOnStart();

            services.AddHttpClient<IAiChatClient, OpenAiCompatibleChatClient>((sp, client) =>
                OpenAiCompatibleChatClient.Configure(client, sp.GetRequiredService<IOptions<OpenAiCompatibleOptions>>().Value));
        }
        else if (provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
        {
            services.AddOptions<OllamaOptions>()
                .Bind(configuration.GetSection(OllamaOptions.SectionName))
                .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "Ollama:BaseUrl must be an absolute URL.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Ollama:Model is required.")
                .ValidateOnStart();

            services.AddHttpClient<IAiChatClient, OllamaChatClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            });
        }
        else
        {
            throw new InvalidOperationException($"Unknown Ai:Provider '{provider}'. Use \"Ollama\" or \"OpenAiCompatible\".");
        }

        return services;
    }
}
