using Microsoft.Extensions.DependencyInjection;
using SupportDesk.Application.Ai;
using SupportDesk.Application.Messaging;
using SupportDesk.Application.Services;

namespace SupportDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Stateless -> one shared instance is enough.
        services.AddSingleton<IMessageFactory, MessageFactory>();

        // Strategies (all registered; the resolver picks one by conversation status).
        services.AddScoped<IReplyStrategy, AiReplyStrategy>();
        services.AddScoped<IReplyStrategy, HumanReplyStrategy>();
        services.AddScoped<IReplyStrategyResolver, ReplyStrategyResolver>();

        // Use cases
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IAdminConversationService, AdminConversationService>();
        services.AddScoped<IAiResponder, AiResponder>();

        return services;
    }
}
