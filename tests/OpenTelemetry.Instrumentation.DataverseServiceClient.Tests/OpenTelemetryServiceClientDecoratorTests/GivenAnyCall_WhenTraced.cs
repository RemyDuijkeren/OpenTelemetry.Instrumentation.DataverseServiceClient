using System.Diagnostics;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace OpenTelemetry.Instrumentation.DataverseServiceClient.Tests;

public class GivenAnyCall_WhenTraced
{
    static readonly Guid s_id = Guid.NewGuid();

    static readonly Dictionary<string, Func<IOrganizationServiceAsync2, Task>> s_asyncCalls = new()
    {
        ["Create"] = s => s.CreateAsync(new Entity("account")),
        ["Create ct"] = s => s.CreateAsync(new Entity("account"), CancellationToken.None),
        ["CreateAndReturn ct"] = s => s.CreateAndReturnAsync(new Entity("account"), CancellationToken.None),
        ["Retrieve"] = s => s.RetrieveAsync("account", s_id, new ColumnSet(true)),
        ["Retrieve ct"] = s => s.RetrieveAsync("account", s_id, new ColumnSet(true), CancellationToken.None),
        ["Update"] = s => s.UpdateAsync(new Entity("account", s_id)),
        ["Update ct"] = s => s.UpdateAsync(new Entity("account", s_id), CancellationToken.None),
        ["Delete"] = s => s.DeleteAsync("account", s_id),
        ["Delete ct"] = s => s.DeleteAsync("account", s_id, CancellationToken.None),
        ["Execute"] = s => s.ExecuteAsync(new OrganizationRequest("WhoAmI")),
        ["Execute ct"] = s => s.ExecuteAsync(new OrganizationRequest("WhoAmI"), CancellationToken.None),
        ["Associate"] = s => s.AssociateAsync("account", s_id, new Relationship("r"), new EntityReferenceCollection()),
        ["Associate ct"] = s => s.AssociateAsync("account", s_id, new Relationship("r"), new EntityReferenceCollection(), CancellationToken.None),
        ["Disassociate"] = s => s.DisassociateAsync("account", s_id, new Relationship("r"), new EntityReferenceCollection()),
        ["Disassociate ct"] = s => s.DisassociateAsync("account", s_id, new Relationship("r"), new EntityReferenceCollection(), CancellationToken.None),
        ["RetrieveMultiple"] = s => s.RetrieveMultipleAsync(new QueryExpression("account")),
        ["RetrieveMultiple ct"] = s => s.RetrieveMultipleAsync(new QueryExpression("account"), CancellationToken.None),
    };

    static readonly Dictionary<string, Action<IOrganizationService>> s_syncCalls = new()
    {
        ["Create"] = s => s.Create(new Entity("account")),
        ["Retrieve"] = s => s.Retrieve("account", s_id, new ColumnSet(true)),
        ["Update"] = s => s.Update(new Entity("account", s_id)),
        ["Delete"] = s => s.Delete("account", s_id),
        ["Execute"] = s => s.Execute(new OrganizationRequest("WhoAmI")),
        ["Associate"] = s => s.Associate("account", s_id, new Relationship("r"), new EntityReferenceCollection()),
        ["Disassociate"] = s => s.Disassociate("account", s_id, new Relationship("r"), new EntityReferenceCollection()),
        ["RetrieveMultiple"] = s => s.RetrieveMultiple(new QueryExpression("account")),
    };

    public static IEnumerable<object[]> AsyncCalls => s_asyncCalls.Keys.Select(name => new object[] { name });
    public static IEnumerable<object[]> SyncCalls => s_syncCalls.Keys.Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(AsyncCalls))]
    public async Task StopActivityAfterTheCallCompletes(string call)
    {
        // Arrange
        var (service, gate) = GatedService.Create();
        var stopped = new List<Activity>();
        using var listener = Listen(stopped);
        var current = Activity.Current;

        // Act
        Task task = s_asyncCalls[call](new OpenTelemetryServiceClientDecorator(service));

        // Assert
        stopped.Should().BeEmpty("the call is still running");
        Activity.Current.Should().BeSameAs(current);
        gate.SetResult();
        await task;
        stopped.Should().ContainSingle().Which.Status.Should().Be(ActivityStatusCode.Unset);
    }

    [Theory]
    [MemberData(nameof(AsyncCalls))]
    public async Task RecordError_WhenAsyncCallFails(string call)
    {
        // Arrange
        var (service, gate) = GatedService.Create();
        var stopped = new List<Activity>();
        using var listener = Listen(stopped);
        gate.SetException(new TimeoutException("too slow"));

        // Act
        Func<Task> act = () => s_asyncCalls[call](new OpenTelemetryServiceClientDecorator(service));

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
        ShouldHaveRecordedError(stopped);
    }

    [Theory]
    [MemberData(nameof(SyncCalls))]
    public void RecordError_WhenSyncCallFails(string call)
    {
        // Arrange
        var (service, gate) = GatedService.Create();
        var stopped = new List<Activity>();
        using var listener = Listen(stopped);
        gate.SetException(new TimeoutException("too slow"));

        // Act
        Action act = () => s_syncCalls[call](new OpenTelemetryServiceClientDecorator(service));

        // Assert
        act.Should().Throw<TimeoutException>();
        ShouldHaveRecordedError(stopped);
    }

    const string FetchXml =
        "<fetch paging-cookie=\"last='Jane Doe'\"><!-- Jane Doe --><entity name=\"contact\"><attribute name=\"fullname\" /><filter>" +
        "<condition attribute=\"fullname\" operator=\"eq\" value=\"Jane Doe\" />" +
        "<condition attribute=\"accountid\" operator=\"in\"><value uiname=\"Jane Doe\">Jane Doe</value></condition>" +
        "</filter></entity></fetch>";

    const string RedactedFetchXml =
        "<fetch paging-cookie=\"?\"><entity name=\"contact\"><attribute name=\"fullname\" /><filter>" +
        "<condition attribute=\"fullname\" operator=\"eq\" value=\"?\" />" +
        "<condition attribute=\"accountid\" operator=\"in\"><value uiname=\"?\">?</value></condition>" +
        "</filter></entity></fetch>";

    [Theory]
    [InlineData(FetchXml, false, RedactedFetchXml)]
    [InlineData(FetchXml, true, FetchXml)]
    [InlineData("<fetch>Jane Doe", false, null)]
    public void RecordFetchXmlValuesOnlyWhenAsked(string fetchXml, bool recordStatementValues, string? expected)
    {
        // Arrange
        var stopped = new List<Activity>();
        using var listener = Listen(stopped);
        var decorator = new OpenTelemetryServiceClientDecorator(NullServiceClient.Instance, recordStatementValues);

        // Act
        decorator.RetrieveMultiple(new FetchExpression(fetchXml));

        // Assert
        stopped.Should().ContainSingle().Which.GetTagItem(ActivityTags.DbStatement).Should().Be(expected);
    }

    [Theory]
    [InlineData(false, "INSERT INTO contact (fullname) VALUES (?)")]
    [InlineData(true, "INSERT INTO contact (fullname) VALUES ('Jane Doe')")]
    public void RecordColumnValuesOnlyWhenAsked(bool recordStatementValues, string expected)
    {
        // Arrange
        var stopped = new List<Activity>();
        using var listener = Listen(stopped);
        var decorator = new OpenTelemetryServiceClientDecorator(NullServiceClient.Instance, recordStatementValues);

        // Act
        decorator.Create(new Entity("contact") { ["fullname"] = "Jane Doe" });

        // Assert
        stopped.Should().ContainSingle().Which.GetTagItem(ActivityTags.DbStatement).Should().Be(expected);
    }

    static void ShouldHaveRecordedError(List<Activity> stopped)
    {
        Activity activity = stopped.Should().ContainSingle().Subject;
        activity.Status.Should().Be(ActivityStatusCode.Error);
        activity.StatusDescription.Should().Be("too slow");
        activity.GetTagItem(ActivityTags.ErrorType).Should().Be("System.TimeoutException");
        activity.Events.Should().ContainSingle().Which.Name.Should().Be(ActivityTags.ExceptionEventName);
    }

    static ActivityListener Listen(List<Activity> stopped)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source == ServiceClientExtensions.DataverseTracer,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = stopped.Add
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    /// <summary>A service where every call waits for, and fails with, the gate.</summary>
    public class GatedService : System.Reflection.DispatchProxy
    {
        readonly TaskCompletionSource _gate = new();

        public static (IOrganizationServiceAsync2 Service, TaskCompletionSource Gate) Create()
        {
            var service = Create<IOrganizationServiceAsync2, GatedService>();
            return (service, ((GatedService)(object)service)._gate);
        }

        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args)
        {
            Type type = method!.ReturnType;
            if (type == typeof(Task)) return _gate.Task;
            if (type == typeof(Task<Guid>)) return WaitFor(Guid.Empty);
            if (type == typeof(Task<Entity>)) return WaitFor(new Entity());
            if (type == typeof(Task<OrganizationResponse>)) return WaitFor(new OrganizationResponse());
            if (type == typeof(Task<EntityCollection>)) return WaitFor(new EntityCollection());

            _gate.Task.GetAwaiter().GetResult();
            return null;
        }

        async Task<T> WaitFor<T>(T result)
        {
            await _gate.Task;
            return result;
        }
    }
}
