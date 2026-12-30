using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.PowerPlatform.Dataverse.Client;
using OpenTelemetry.Trace;

namespace OpenTelemetry.Instrumentation.DataverseServiceClient.Tests;

public class AddDataverseServiceClientInstrumentation
{
    [Fact]
    public void AddDataverseActivitySourceToTracerProviderBuilder()
    {
        // Arrange
        var tracerBuilder = Substitute.For<TracerProviderBuilder>();

        // Act
        tracerBuilder.AddDataverseServiceClientInstrumentation();

        // Assert
        tracerBuilder.Received(1).AddSource(Arg.Is<string>(x =>  x == ServiceClientExtensions.DataverseTracer.Name));
    }

    [Fact]
    public void AddDataverseTracerToTracerProvider()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var tracerProvider = serviceProvider.GetRequiredService<TracerProvider>();
        var dataverseTracer = tracerProvider.GetTracer(ServiceClientExtensions.DataverseTracer.Name);

        dataverseTracer.Should().NotBeNull();
    }

    [Fact]
    public void ReplaceWithDecorator_When_OrganizationServiceAsync2Registration()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        services.AddSingleton<IOrganizationServiceAsync2>(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationServiceAsync2>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBe(serviceClientStub);
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void ReplaceWithDecorator_When_OrganizationServiceAsyncRegistration()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync>();
        services.AddSingleton<IOrganizationServiceAsync>(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationServiceAsync>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBe(serviceClientStub);
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void ReplaceWithDecorator_When_OrganizationServiceRegistration()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationService>();
        services.AddSingleton<IOrganizationService>(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationService>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBe(serviceClientStub);
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void ReplaceWithDecorator_When_ServiceRegisteredAsInstance()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        services.AddSingleton(serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationServiceAsync2>();

        orgService.Should().NotBe(serviceClientStub);
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void ReplaceWithDecorator_When_ServiceRegisteredUsingFactoryMethod()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        services.AddSingleton(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationServiceAsync2>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBe(serviceClientStub);
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void ReplaceWithDecorator_When_ServiceRegisteredAsType()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IOrganizationService,NullServiceClient>();

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationService>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBeOfType<NullServiceClient>();
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void ReplaceWithSingletonDecorator_When_ServiceRegisteredAsSingleton()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        services.AddSingleton<IOrganizationServiceAsync2>(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationServiceAsync2>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBe(serviceClientStub);
        serviceProvider.GetRequiredService<IOrganizationServiceAsync2>().Should().BeSameAs(orgService);
    }

    [Fact]
    public void ReplaceWithScopedDecorator_When_ServiceRegisteredAsScoped()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        services.AddScoped<IOrganizationServiceAsync2>(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();

        var scope1 = serviceProvider.CreateScope();
        var scope2 = serviceProvider.CreateScope();

        var orgService1 = scope1.ServiceProvider.GetRequiredService<IOrganizationServiceAsync2>();
        var orgService2 = scope2.ServiceProvider.GetRequiredService<IOrganizationServiceAsync2>();

        orgService1.Should().NotBeNull();
        orgService2.Should().NotBeNull();
        orgService1.Should().NotBe(serviceClientStub);
        orgService2.Should().NotBe(serviceClientStub);

        orgService1.Should().NotBeSameAs(orgService2);
    }

    [Fact]
    public void ReplaceWithTransientDecorator_When_ServiceRegisteredAsTransient()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        services.AddTransient<IOrganizationServiceAsync2>(_ => serviceClientStub);

        // Act
        services.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddDataverseServiceClientInstrumentation());

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationServiceAsync2>();

        orgService.Should().NotBeNull();
        orgService.Should().NotBe(serviceClientStub);
        serviceProvider.GetRequiredService<IOrganizationServiceAsync2>().Should().NotBeSameAs(orgService);
    }

    [Fact]
    public void ReplaceWithDecorator_When_TypeHasConstructorDependencies()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IOrganizationServiceAsync2>());
        services.AddSingleton<IOrganizationService, ServiceWithDependency>();

        // Act
        services.AddOpenTelemetry().WithTracing(builder => builder.AddDataverseServiceClientInstrumentation());

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        serviceProvider.GetRequiredService<IOrganizationService>().Should().BeOfType<OpenTelemetryServiceClientDecorator>();
    }

    [Fact]
    public void DecorateOnce_When_RegistrationForwardsToAnotherOne()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IOrganizationServiceAsync2>());
        services.AddSingleton<IOrganizationService>(sp => sp.GetRequiredService<IOrganizationServiceAsync2>());

        // Act
        services.AddOpenTelemetry().WithTracing(builder => builder.AddDataverseServiceClientInstrumentation());

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        serviceProvider.GetRequiredService<IOrganizationService>()
            .Should().BeSameAs(serviceProvider.GetRequiredService<IOrganizationServiceAsync2>());
    }

    [Fact]
    public void KeepLastRegistrationWinning_When_ServiceIsRegisteredTwice()
    {
        // Arrange
        var first = Substitute.For<IOrganizationService>();
        var last = Substitute.For<IOrganizationService>();
        var services = new ServiceCollection();
        services.AddSingleton(first);
        services.AddSingleton(last);

        // Act
        services.AddOpenTelemetry().WithTracing(builder => builder.AddDataverseServiceClientInstrumentation());

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        var orgService = serviceProvider.GetRequiredService<IOrganizationService>();
        orgService.Should().BeOfType<OpenTelemetryServiceClientDecorator>();
        orgService.Delete("account", Guid.Empty);
        last.Received(1).Delete("account", Guid.Empty);
        first.DidNotReceive().Delete(Arg.Any<string>(), Arg.Any<Guid>());
    }

    [Fact]
    public void KeepKeyedRegistrationAndWarn_When_ServiceIsKeyed()
    {
        // Arrange
        var serviceClientStub = Substitute.For<IOrganizationServiceAsync2>();
        var logs = new LogCollector();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logs));
        services.AddKeyedSingleton("crm", serviceClientStub);

        // Act
        services.AddOpenTelemetry().WithTracing(builder => builder.AddDataverseServiceClientInstrumentation());

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        serviceProvider.GetRequiredService<TracerProvider>();
        serviceProvider.GetRequiredKeyedService<IOrganizationServiceAsync2>("crm").Should().BeSameAs(serviceClientStub);
        logs.Warnings.Should().ContainSingle().Which.Should().Contain("keyed service");
    }

    [Fact]
    public void Warn_When_ServiceIsRegisteredAfterInstrumentation()
    {
        // Arrange
        var logs = new LogCollector();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logs));

        // Act
        services.AddOpenTelemetry().WithTracing(builder => builder.AddDataverseServiceClientInstrumentation());
        services.AddSingleton(Substitute.For<IOrganizationServiceAsync2>());

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        serviceProvider.GetRequiredService<TracerProvider>();
        logs.Warnings.Should().ContainSingle().Which.Should().Contain("Register the service client first");
    }

    [Fact]
    public void NotWarn_When_AllServicesAreDecorated()
    {
        // Arrange
        var logs = new LogCollector();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logs));
        services.AddSingleton(Substitute.For<IOrganizationServiceAsync2>());

        // Act
        services.AddOpenTelemetry().WithTracing(builder => builder
            .AddDataverseServiceClientInstrumentation()
            .AddDataverseServiceClientInstrumentation());
        services.AddSingleton<IOrganizationService>(new OpenTelemetryServiceClientDecorator(Substitute.For<IOrganizationService>()));

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        serviceProvider.GetRequiredService<TracerProvider>();
        logs.Warnings.Should().BeEmpty();
    }

    static readonly Dictionary<string, Action<IServiceCollection, DisposableService>> s_registrations = new()
    {
        ["singleton instance"] = (services, client) => services.AddSingleton<IOrganizationService>(client),
        ["singleton factory"] = (services, client) => services.AddSingleton<IOrganizationService>(_ => client),
        ["scoped factory"] = (services, client) => services.AddScoped<IOrganizationService>(_ => client),
        ["transient factory"] = (services, client) => services.AddTransient<IOrganizationService>(_ => client),
        ["scoped type"] = (services, client) => services.AddSingleton(client.Counter).AddScoped<IOrganizationService, DisposableService>(),
        ["forwarded"] = (services, client) => services
            .AddSingleton<IOrganizationServiceAsync2>(_ => client)
            .AddSingleton<IOrganizationService>(sp => sp.GetRequiredService<IOrganizationServiceAsync2>()),
    };

    public static IEnumerable<object[]> Registrations => s_registrations.Keys.Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(Registrations))]
    public void DisposeServiceLikeWithoutInstrumentation(string registration)
    {
        CountDisposals(registration, instrumented: true).Should().Be(CountDisposals(registration, instrumented: false));
    }

    static (int AfterScope, int AfterProvider) CountDisposals(string registration, bool instrumented)
    {
        var counter = new DisposalCounter();
        var services = new ServiceCollection();
        s_registrations[registration](services, new DisposableService(counter));
        if (instrumented)
            services.AddOpenTelemetry().WithTracing(builder => builder.AddDataverseServiceClientInstrumentation());

        int afterScope;
        using (var serviceProvider = services.BuildServiceProvider())
        {
            using (var scope = serviceProvider.CreateScope())
                scope.ServiceProvider.GetRequiredService<IOrganizationService>().Delete("account", Guid.Empty);
            afterScope = counter.Count;
        }

        return (afterScope, counter.Count);
    }

    public class DisposalCounter
    {
        public int Count { get; set; }
    }

    class DisposableService : NullServiceClient, IOrganizationServiceAsync2, IDisposable
    {
        public DisposableService(DisposalCounter counter) => Counter = counter;
        public DisposalCounter Counter { get; }
        public void Dispose() => Counter.Count++;

        public Task<Guid> CreateAsync(Entity entity) => throw new NotSupportedException();
        public Task<Guid> CreateAsync(Entity entity, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Entity> CreateAndReturnAsync(Entity entity, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Entity> RetrieveAsync(string entityName, Guid id, ColumnSet columnSet) => throw new NotSupportedException();
        public Task<Entity> RetrieveAsync(string entityName, Guid id, ColumnSet columnSet, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(Entity entity) => throw new NotSupportedException();
        public Task UpdateAsync(Entity entity, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(string entityName, Guid id) => throw new NotSupportedException();
        public Task DeleteAsync(string entityName, Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<OrganizationResponse> ExecuteAsync(OrganizationRequest request) => throw new NotSupportedException();
        public Task<OrganizationResponse> ExecuteAsync(OrganizationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<EntityCollection> RetrieveMultipleAsync(QueryBase query) => throw new NotSupportedException();
        public Task<EntityCollection> RetrieveMultipleAsync(QueryBase query, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AssociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) => throw new NotSupportedException();
        public Task AssociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DisassociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) => throw new NotSupportedException();
        public Task DisassociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    class ServiceWithDependency : NullServiceClient
    {
        public ServiceWithDependency(IOrganizationServiceAsync2 dependency) => dependency.Should().NotBeNull();
    }

    sealed class LogCollector : ILoggerProvider, ILogger
    {
        public List<string> Warnings { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning) Warnings.Add(formatter(state, exception));
        }

        public void Dispose() { }
    }
}
