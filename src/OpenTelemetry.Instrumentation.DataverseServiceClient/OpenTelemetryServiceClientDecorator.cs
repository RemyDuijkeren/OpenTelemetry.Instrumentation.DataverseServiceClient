using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace OpenTelemetry.Instrumentation.DataverseServiceClient;

/// <summary>Decorator class that adds OpenTelemetry instrumentation to an instance of <see cref="IOrganizationServiceAsync2" />.</summary>
public class OpenTelemetryServiceClientDecorator : IOrganizationServiceAsync2
{
    readonly IOrganizationService _service;
    readonly bool _recordStatementValues;
    internal ServiceClient? InternalServiceClient => _service as ServiceClient;
    IOrganizationService Service => _service;
    IOrganizationServiceAsync ServiceAsync => _service as IOrganizationServiceAsync ??
                                              throw new InvalidOperationException($"Wrapped service client is not a {typeof(IOrganizationServiceAsync)}!");
    IOrganizationServiceAsync2 ServiceAsync2 => _service as IOrganizationServiceAsync2 ??
                                                throw new InvalidOperationException($"Wrapped service client is not a {typeof(IOrganizationServiceAsync2)}!");
    Guid ConnectedOrgId => _service is ServiceClient client ? client.ConnectedOrgId : Guid.Empty;

    /// <summary>Decorator for the <see cref="IOrganizationServiceAsync2" /> interface that adds OpenTelemetry instrumentation.</summary>
    /// <param name="serviceClient">The instance of <see cref="IOrganizationService"/> that will be decorated.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="serviceClient"/> is null.</exception>
    public OpenTelemetryServiceClientDecorator(IOrganizationService? serviceClient)
        : this(serviceClient, recordStatementValues: false)
    {
    }

    /// <summary>Decorator for the <see cref="IOrganizationServiceAsync2" /> interface that adds OpenTelemetry instrumentation.</summary>
    /// <param name="serviceClient">The instance of <see cref="IOrganizationService"/> that will be decorated.</param>
    /// <param name="recordStatementValues">True to record column and filter values in the statement, which can be personal data. By default they are replaced with a <c>?</c>.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="serviceClient"/> is null.</exception>
    public OpenTelemetryServiceClientDecorator(IOrganizationService? serviceClient, bool recordStatementValues)
    {
        _service = serviceClient ?? throw new ArgumentNullException(nameof(serviceClient));
        _recordStatementValues = recordStatementValues;
    }

    /// <inheritdoc />
    public Guid Create(Entity entity) =>
        Trace(
            () => Service.StartDataverseActivity(entity, entity?.ToInsertStatement(_recordStatementValues)),
            activity =>
            {
                Guid id = Service.Create(entity);
                activity?.SetTag(ActivityTags.DataverseEntityId, id.ToString());
                return id;
            });

    /// <inheritdoc />
    public Entity Retrieve(string entityName, Guid id, ColumnSet columnSet) =>
        Trace(
            () => Service.StartDataverseActivity(entityName, id, new EntityReference(entityName, id).ToSelectStatement(columnSet)),
            _ => Service.Retrieve(entityName, id, columnSet));

    /// <inheritdoc />
    public void Update(Entity entity) =>
        Trace(
            () => Service.StartDataverseActivity(entity, entity?.ToUpdateStatement(_recordStatementValues)),
            () => Service.Update(entity));

    /// <inheritdoc />
    public void Delete(string entityName, Guid id) =>
        Trace(
            () => Service.StartDataverseActivity(entityName, id, new EntityReference(entityName, id).ToDeleteStatement()),
            () => Service.Delete(entityName, id));

    /// <inheritdoc />
    public OrganizationResponse Execute(OrganizationRequest request) =>
        Trace(
            () => StartRequestActivity(request),
            _ => Service.Execute(request));

    /// <inheritdoc />
    public void Associate(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) =>
        Trace(
            () => Service.StartDataverseActivity(entityName, entityId),
            () => Service.Associate(entityName, entityId, relationship, relatedEntities));

    /// <inheritdoc />
    public void Disassociate(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) =>
        Trace(
            () => Service.StartDataverseActivity(entityName, entityId),
            () => Service.Disassociate(entityName, entityId, relationship, relatedEntities));

    /// <inheritdoc />
    public EntityCollection RetrieveMultiple(QueryBase query) =>
        Trace(
            () => StartQueryActivity(query),
            _ => Service.RetrieveMultiple(query));

    /// <inheritdoc />
    public Task<Guid> CreateAsync(Entity entity) =>
        TraceAsync(
            () => ServiceAsync.StartDataverseActivity(entity, entity?.ToInsertStatement(_recordStatementValues)),
            async activity =>
            {
                Guid id = await ServiceAsync.CreateAsync(entity).ConfigureAwait(false);
                activity?.SetTag(ActivityTags.DataverseEntityId, id.ToString());
                return id;
            });

    /// <inheritdoc />
    public Task<Entity> RetrieveAsync(string entityName, Guid id, ColumnSet columnSet) =>
        TraceAsync(
            () => ServiceAsync.StartDataverseActivity(entityName, id, new EntityReference(entityName, id).ToSelectStatement(columnSet)),
            _ => ServiceAsync.RetrieveAsync(entityName, id, columnSet));

    /// <inheritdoc />
    public Task UpdateAsync(Entity entity) =>
        TraceAsync(
            () => ServiceAsync.StartDataverseActivity(entity, entity?.ToUpdateStatement(_recordStatementValues)),
            () => ServiceAsync.UpdateAsync(entity));

    /// <inheritdoc />
    public Task DeleteAsync(string entityName, Guid id) =>
        TraceAsync(
            () => ServiceAsync.StartDataverseActivity(entityName, id, new EntityReference(entityName, id).ToDeleteStatement()),
            () => ServiceAsync.DeleteAsync(entityName, id));

    /// <inheritdoc />
    public Task<OrganizationResponse> ExecuteAsync(OrganizationRequest request) =>
        TraceAsync(
            () => StartRequestActivity(request),
            _ => ServiceAsync.ExecuteAsync(request));

    /// <inheritdoc />
    public Task AssociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) =>
        TraceAsync(
            () => ServiceAsync.StartDataverseActivity(entityName, entityId),
            () => ServiceAsync.AssociateAsync(entityName, entityId, relationship, relatedEntities));

    /// <inheritdoc />
    public Task DisassociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) =>
        TraceAsync(
            () => ServiceAsync.StartDataverseActivity(entityName, entityId),
            () => ServiceAsync.DisassociateAsync(entityName, entityId, relationship, relatedEntities));

    /// <inheritdoc />
    public Task<EntityCollection> RetrieveMultipleAsync(QueryBase query) =>
        TraceAsync(
            () => StartQueryActivity(query),
            _ => ServiceAsync.RetrieveMultipleAsync(query));

    /// <inheritdoc />
    public Task<Guid> CreateAsync(Entity entity, CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entity, entity?.ToInsertStatement(_recordStatementValues)),
            async activity =>
            {
                Guid id = await ServiceAsync2.CreateAsync(entity, cancellationToken).ConfigureAwait(false);
                activity?.SetTag(ActivityTags.DataverseEntityId, id.ToString());
                return id;
            });

    /// <inheritdoc />
    public Task<Entity> CreateAndReturnAsync(Entity entity, CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entity, entity?.ToInsertStatement(_recordStatementValues)),
            async activity =>
            {
                Entity createdEntity = await ServiceAsync2.CreateAndReturnAsync(entity, cancellationToken).ConfigureAwait(false);
                activity?.SetTag(ActivityTags.DataverseEntityId, createdEntity.Id.ToString());
                return createdEntity;
            });

    /// <inheritdoc />
    public Task<Entity> RetrieveAsync(string entityName, Guid id, ColumnSet columnSet, CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entityName, id, new EntityReference(entityName, id).ToSelectStatement(columnSet)),
            _ => ServiceAsync2.RetrieveAsync(entityName, id, columnSet, cancellationToken));

    /// <inheritdoc />
    public Task UpdateAsync(Entity entity, CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entity, entity?.ToUpdateStatement(_recordStatementValues)),
            () => ServiceAsync2.UpdateAsync(entity, cancellationToken));

    /// <inheritdoc />
    public Task DeleteAsync(string entityName, Guid id, CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entityName, id, new EntityReference(entityName, id).ToDeleteStatement()),
            () => ServiceAsync2.DeleteAsync(entityName, id, cancellationToken));

    /// <inheritdoc />
    public Task<OrganizationResponse> ExecuteAsync(OrganizationRequest request, CancellationToken cancellationToken) =>
        TraceAsync(
            () => StartRequestActivity(request),
            _ => ServiceAsync2.ExecuteAsync(request, cancellationToken));

    /// <inheritdoc />
    public Task AssociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities,
        CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entityName, entityId),
            () => ServiceAsync2.AssociateAsync(entityName, entityId, relationship, relatedEntities, cancellationToken));

    /// <inheritdoc />
    public Task DisassociateAsync(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities,
        CancellationToken cancellationToken) =>
        TraceAsync(
            () => ServiceAsync2.StartDataverseActivity(entityName, entityId),
            () => ServiceAsync2.DisassociateAsync(entityName, entityId, relationship, relatedEntities, cancellationToken));

    /// <inheritdoc />
    public Task<EntityCollection> RetrieveMultipleAsync(QueryBase query, CancellationToken cancellationToken) =>
        TraceAsync(
            () => StartQueryActivity(query),
            _ => ServiceAsync2.RetrieveMultipleAsync(query, cancellationToken));

    public static explicit operator ServiceClient(OpenTelemetryServiceClientDecorator decorator) =>
        decorator._service as ServiceClient ?? throw new InvalidOperationException("Decorated client is not a ServiceClient. Cannot cast to ServiceClient!");

    Activity? StartRequestActivity(OrganizationRequest? request, [CallerMemberName] string? operation = null)
    {
        if (request is null) return Service.StartDataverseActivity(operation: operation);

        string? entityName = request.Parameters.TryGetValue("LogicalName", out var logicalName) ? logicalName?.ToString() : null;
        if (entityName is null && request.Parameters.TryGetValue("Target", out var target))
        {
            entityName = target switch
            {
                Entity entity => entity.LogicalName,
                EntityReference entityReference => entityReference.LogicalName,
                _ => target?.GetType().Name
            };
        }

        return Service.StartDataverseActivity(entityName: entityName, operation: request.RequestName);
    }

    Activity? StartQueryActivity(QueryBase? query, [CallerMemberName] string? operation = null)
    {
        switch (query)
        {
            // TODO: format QueryExpression and QueryByAttribute to a statement to be used in the activity
            case QueryExpression queryExpression:
                return Service.StartDataverseActivity(queryExpression.EntityName, operation: operation);
            case QueryByAttribute queryByAttribute:
                return Service.StartDataverseActivity(queryByAttribute.EntityName, operation: operation);
            case FetchExpression fetchExpression:
                Activity? activity = Service.StartDataverseActivity(operation: operation);
                // Set after the start, so the query is only parsed when someone is listening
                activity?.SetTag(ActivityTags.DbStatement,
                    _recordStatementValues ? fetchExpression.Query : EntityExtensions.RedactFetchXml(fetchExpression.Query));
                return activity;
            default:
                return null;
        }
    }

    static void Trace(Func<Activity?> start, Action call) =>
        Trace<object?>(start, _ =>
        {
            call();
            return null;
        });

    static T Trace<T>(Func<Activity?> start, Func<Activity?, T> call)
    {
        using Activity? activity = start();
        try
        {
            return call(activity);
        }
        catch (Exception exception)
        {
            RecordError(activity, exception);
            throw;
        }
    }

    static Task TraceAsync(Func<Activity?> start, Func<Task> call) =>
        TraceAsync<object?>(start, async _ =>
        {
            await call().ConfigureAwait(false);
            return null;
        });

    // The activity must start inside this async method: started by the caller it would stay behind as the caller's Activity.Current
    static async Task<T> TraceAsync<T>(Func<Activity?> start, Func<Activity?, Task<T>> call)
    {
        using Activity? activity = start();
        try
        {
            return await call(activity).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            RecordError(activity, exception);
            throw;
        }
    }

    static void RecordError(Activity? activity, Exception exception)
    {
        if (activity is null) return;

        // ToString instead of FullName, which adds assembly versions to generic types like FaultException<OrganizationServiceFault>
        var type = exception.GetType().ToString();
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.SetTag(ActivityTags.ErrorType, type);
        activity.AddEvent(new ActivityEvent(ActivityTags.ExceptionEventName, tags: new ActivityTagsCollection
        {
            [ActivityTags.ExceptionType] = type,
            [ActivityTags.ExceptionMessage] = exception.Message,
            [ActivityTags.ExceptionStacktrace] = exception.ToString()
        }));
    }
}
