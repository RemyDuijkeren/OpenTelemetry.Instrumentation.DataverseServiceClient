using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using OpenTelemetry.Trace;

namespace OpenTelemetry.Instrumentation.DataverseServiceClient;

public static class DataverseServiceClientTracerProviderBuilderExtensions
{
    /// <summary>Adds Dataverse Service Client instrumentation to the <see cref="TracerProviderBuilder"/>.</summary>
    /// <param name="builder">The <see cref="TracerProviderBuilder"/> to add the instrumentation to.</param>
    /// <returns>The supplied <see cref="TracerProviderBuilder"/> for chaining.</returns>
    /// <remarks>
    /// This method adds Dataverse <see cref="ActivitySource"/> to the <see cref="TracerProviderBuilder"/> and
    /// replaces any already registered <see cref="IOrganizationService"/>, <see cref="IOrganizationServiceAsync"/> or
    /// <see cref="IOrganizationServiceAsync2"/> by decorating it with the <see cref="OpenTelemetryServiceClientDecorator"/>.
    /// Call it after registering the service client: later registrations and keyed services are not decorated, for which a warning is logged.
    /// </remarks>
    public static TracerProviderBuilder AddDataverseServiceClientInstrumentation(this TracerProviderBuilder builder)
    {
        builder.AddSource(ServiceClientExtensions.DataverseTracer.Name);

        builder.ConfigureServices(services =>
        {
            DecorateOrganizationServices(services);

            if (builder is IDeferredTracerProviderBuilder deferredBuilder)
                deferredBuilder.Configure((serviceProvider, _) => WarnAboutUntracedServices(services, serviceProvider));
        });

        return builder;
    }

    /// <summary>Replaces every organization service registration, in place and with the same lifetime, by one that decorates it with the <see cref="OpenTelemetryServiceClientDecorator"/>.</summary>
    static void DecorateOrganizationServices(IServiceCollection services)
    {
        for (var i = 0; i < services.Count; i++)
        {
            ServiceDescriptor original = services[i];
            // shortcut: keyed services are not traced, decorate them once the minimum OpenTelemetry version brings in DependencyInjection 8 or higher
            if (!IsOrganizationService(original) || IsKeyed(original) || original is DecoratedServiceDescriptor) continue;

            services[i] = new DecoratedServiceDescriptor(original.ServiceType, serviceProvider => Decorate(original, serviceProvider), original.Lifetime);
        }
    }

    static object Decorate(ServiceDescriptor original, IServiceProvider serviceProvider)
    {
        var service = original.ImplementationInstance ??
                      original.ImplementationFactory?.Invoke(serviceProvider) ??
                      ActivatorUtilities.CreateInstance(serviceProvider, original.ImplementationType!);

        // Already decorated when the registration forwards to another decorated one. Decorating again would trace every call twice.
        if (service is OpenTelemetryServiceClientDecorator decorator) return decorator;

        // The container disposes what a factory returns, but never an instance that was handed to it
        return service is IDisposable && original.ImplementationInstance is null
            ? new DisposableDecorator((IOrganizationService)service)
            : new OpenTelemetryServiceClientDecorator((IOrganizationService)service);
    }

    static void WarnAboutUntracedServices(IServiceCollection services, IServiceProvider serviceProvider)
    {
        foreach (ServiceDescriptor descriptor in services.Where(IsOrganizationService))
        {
            if (descriptor is DecoratedServiceDescriptor) continue;

            var keyed = IsKeyed(descriptor);
            if (!keyed && descriptor.ImplementationInstance is OpenTelemetryServiceClientDecorator) continue;

            serviceProvider.GetService<ILoggerFactory>()?
                .CreateLogger(typeof(DataverseServiceClientTracerProviderBuilderExtensions).FullName!)
                .LogWarning(
                    "The {Lifetime} registration of {ServiceType} is not traced, because {Reason}",
                    descriptor.Lifetime,
                    descriptor.ServiceType,
                    keyed
                        ? "it is a keyed service. Wrap it in an OpenTelemetryServiceClientDecorator yourself."
                        : "it was added after AddDataverseServiceClientInstrumentation(). Register the service client first.");
        }
    }

    static bool IsOrganizationService(ServiceDescriptor descriptor) =>
        descriptor.ServiceType == typeof(IOrganizationService) ||
        descriptor.ServiceType == typeof(IOrganizationServiceAsync) ||
        descriptor.ServiceType == typeof(IOrganizationServiceAsync2);

    // Reflection, because the property only exists since DependencyInjection 8 and we support lower versions
    static bool IsKeyed(ServiceDescriptor descriptor) =>
        typeof(ServiceDescriptor).GetProperty("IsKeyedService")?.GetValue(descriptor) is true;

    /// <summary>Lets the container dispose the decorated service, which it can't see itself.</summary>
    sealed class DisposableDecorator : OpenTelemetryServiceClientDecorator, IDisposable
    {
        readonly IDisposable _disposable;

        public DisposableDecorator(IOrganizationService service) : base(service) => _disposable = (IDisposable)service;

        public void Dispose() => _disposable.Dispose();
    }

    /// <summary>Marks a registration as decorated.</summary>
    sealed class DecoratedServiceDescriptor : ServiceDescriptor
    {
        public DecoratedServiceDescriptor(Type serviceType, Func<IServiceProvider, object> factory, ServiceLifetime lifetime)
            : base(serviceType, factory, lifetime)
        {
        }
    }
}
