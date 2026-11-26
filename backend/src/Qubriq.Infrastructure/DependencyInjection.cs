using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Qubriq.Application.Auth.Interfaces;
using Qubriq.Application.Auth.Validators;
using Qubriq.Application.Compliance.Interfaces;
using Qubriq.Application.Delivery.Interfaces;
using Qubriq.Application.Disruptions.Interfaces;
using Qubriq.Application.Fleet.Interfaces;
using Qubriq.Application.LoadPlanning.Interfaces;
using Qubriq.Application.ML.Interfaces;
using Qubriq.Application.Routing.Interfaces;
using Qubriq.Application.Shipments.Interfaces;
using Qubriq.Application.Tracking.Interfaces;
using Qubriq.Infrastructure.Auth;
using Qubriq.Infrastructure.Compliance;
using Qubriq.Infrastructure.Delivery;
using Qubriq.Infrastructure.Disruptions;
using Qubriq.Infrastructure.Fleet;
using Qubriq.Infrastructure.LoadPlanning;
using Qubriq.Infrastructure.ML;
using Qubriq.Infrastructure.Routing;
using Qubriq.Infrastructure.Shipments;
using Qubriq.Infrastructure.Tracking;

namespace Qubriq.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IOAuthTokenValidator, GoogleOAuthTokenValidator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IShipmentService, ShipmentService>();
        services.AddScoped<IFleetService, FleetService>();
        services.AddScoped<ILoadPlanningService, LoadPlanningService>();
        services.AddHttpClient<IRoutingProvider, OpenRouteServiceProvider>();
        services.AddScoped<IRoutePlanningService, RoutePlanningService>();
        services.AddScoped<IEWayBillService, EWayBillService>();
        services.AddHostedService<EWayBillMonitorJob>();
        services.AddScoped<ITrackingService, TrackingService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IDeliveryNotificationService, DeliveryNotificationService>();
        services.AddScoped<IMlPredictionService, MlPredictionService>();
        services.AddScoped<IDisruptionService, DisruptionService>();
        return services;
    }
}
