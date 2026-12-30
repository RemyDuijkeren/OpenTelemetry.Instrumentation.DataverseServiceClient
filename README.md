# Dataverse ServiceClient Instrumentation for OpenTelemetry .NET

![CI](https://github.com/RemyDuijkeren/OpenTelemetry.Instrumentation.DataverseServiceClient/workflows/CI/badge.svg)
[![NuGet](https://img.shields.io/nuget/v/RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient.svg)](https://www.nuget.org/packages/RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient)
[![NuGet](https://img.shields.io/nuget/dt/RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient.svg)](https://www.nuget.org/packages/RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient)

This is an [Instrumentation Library](https://github.com/open-telemetry/opentelemetry-specification/blob/main/specification/glossary.md#instrumentation-library),
which instruments [Dataverse ServiceClient](https://github.com/microsoft/PowerPlatform-DataverseServiceClient) and
 collects traces about incoming Dataverse requests.

This component is based on the [v1.24](https://github.com/open-telemetry/semantic-conventions/tree/v1.24.0/docs/database)
of database semantic conventions. For details on the default set of attributes that
are added, checkout [Traces](#traces) sections below.

Application Insights example:
![end-to-end-transaction-details.png](docs/end-to-end-transaction-details.png)

## Getting Started

### Step 1: Install Package

Add a reference to
the [`RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient`](https://www.nuget.org/packages/RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient)
package. Also, add any other instrumentation and exporters you will need.

```shell
dotnet add package RemyDuijkeren.OpenTelemetry.Instrumentation.DataverseServiceClient
```

### Step 2: Enable Dataverse ServiceClient Instrumentation at application startup

Dataverse ServiceClient instrumentation must be enabled at application startup, when setting up the host for
OpenTelemetry. See the
package [`OpenTelemetry.Extensions.Hosting`](https://github.com/open-telemetry/opentelemetry-dotnet/blob/main/src/OpenTelemetry.Extensions.Hosting/README.md)
for more info how to add OpenTelemetry to the
application.

The following example demonstrates adding Dataverse ServiceClient instrumentation within the extension method
`WithTracing()` on the `OpenTelemetryBuilder`. The extension method `AddDataverseServiceClientInstrumentation()`
registers the instrumentation to the `TracerProvider` and tries to replace any registered `IOrganizationService`,
`IOrganizationServiceAsync` or `IOrganizationServiceAsync2` by wrapping the service into
`OpenTelemetryServiceClientDecorator` that will do the actual tracing.

Register the service client before calling `AddDataverseServiceClientInstrumentation()`. Clients that are registered later,
and keyed services, are not traced. If your application has logging set up, a warning is logged for those when the
`TracerProvider` is created.

This example also sets up the Console Exporter, which requires adding the
package [`OpenTelemetry.Exporter.Console`](https://github.com/open-telemetry/opentelemetry-dotnet/tree/main/src/OpenTelemetry.Exporter.Console)
to the application.

```csharp
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;

public void ConfigureServices(IServiceCollection services)
{
    services.AddOpenTelemetry()
        .WithTracing(builder => builder
            .AddDataverseServiceClientInstrumentation()
            .AddConsoleExporter());
}
```

Optional create the `OpenTelemetryServiceClientDecorator` manually by passing it a `ServiceClient` like:

```csharp
using Microsoft.PowerPlatform.Dataverse.Client;
using OpenTelemetry.Instrumentation.DataverseServiceClient;

// Add 'OpenTelemetry.Instrumentation.DataverseServiceClient' as source

// Create ServiceClient and wrap it into OpenTelemetryServiceClientDecorator
var serviceClient = new ServiceClient(new ConnectionOptions { /* your config */ } );
IOrganizationServiceAsync2 decoratedServiceClient = new OpenTelemetryServiceClientDecorator(serviceClient);

// Use the decoratedServiceClient as you would use the serviceClient
var response = decoratedServiceClient.Execute(new WhoAmIRequest());
```

## Traces

The following list of attributes is added by default on activity.
See [db-spans](https://github.com/open-telemetry/semantic-conventions/blob/v1.23.0/docs/database/database-spans.md)
for more details about each attribute:

* `db.operation`
* `db.sql.table`
* `db.statement`
* `db.system`
* `db.name`
* `db.connection_string`
* `db.user`
* `db.dataverse.organization_id`
* `db.dataverse.organization_version`
* `db.dataverse.geo`
* `error.type`
* `server.address`
* `server.port`

Column values in creates and updates, and filter values in FetchXML, are replaced with a `?` in `db.statement`, because
they can be personal data. Record ids are kept. To record the values as well:

```csharp
builder.AddDataverseServiceClientInstrumentation(recordStatementValues: true)

// or when you create the decorator manually
new OpenTelemetryServiceClientDecorator(serviceClient, recordStatementValues: true)
```

A failed call sets the status of the activity to error, sets `error.type` and adds an `exception` event. The exception
message is recorded as Dataverse returned it.

Application Insights example:

![dependency-properties.png](docs/dependency-properties.png)

## Add Custom Activities

When you have helper methods for Dataverse calls that you want to trace, you can create custom activities, using the
extension method `StartDataverseActivity`:

```csharp
public class DataverseHelper
{
    private readonly IOrganizationService _service;

    public DataverseHelper(IOrganizationService service)
    {
        _service = service;
    }

    public void MyFirstHelperMethod()
    {
        using Activity? activity = _service.StartDataverseActivity();

        // Add custom attributes (optional)
        activity?.SetTag("custom.tag", "custom value");

        // Use the service with your own logic
        var response = _service.Execute(new WhoAmIRequest());
    }
}
```

There are overloads for `StartDataverseActivity` to pass in the `Entity` or `EntityReference`, _statement_ and
_operation_. By default, the _operation_ is the name of the method that called `StartDataverseActivity`, in this example
`MyFirstHelperMethod`.

## References

* [OpenTelemetry Project](https://opentelemetry.io/)
* [Implementing Instrumentation Library](https://github.com/open-telemetry/opentelemetry-dotnet/blob/main/docs/trace/extending-the-sdk/README.md#instrumentation-library)
