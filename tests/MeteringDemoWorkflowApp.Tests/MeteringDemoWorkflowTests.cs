using Dapr.Workflow;
using MeteringDemoWorkflowApp;
using NSubstitute;
using Xunit;

namespace MeteringDemoWorkflowApp.Tests;

public class MeteringDemoWorkflowTests
{
    private static readonly MeteringDemoInput Input = new("ada@example.com", ["one", "two"]);

    [Fact]
    public async Task RunAsync_WhenCustomerIdentified_CallsMeteredChildWorkflowAndReturnsItsResponse()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<IdentifyCustomerOutput>(
                Arg.Is(nameof(IdentifyCustomer)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(new IdentifyCustomerOutput("cus_1", true)));
        context.CallChildWorkflowAsync<MeteredActivityWorkflowOutput>(
                Arg.Is(nameof(MeteredActivityWorkflow)), Arg.Any<object?>(), Arg.Any<ChildWorkflowTaskOptions?>())
            .Returns(Task.FromResult(new MeteredActivityWorkflowOutput(
                new LLMOutput(["answer 1", "answer 2"], true), true)));

        var result = await new MeteringDemoWorkflow().RunAsync(context, Input);

        Assert.True(result.IsSuccess);
        Assert.Equal(["answer 1", "answer 2"], result.Response);

        var identifyInput = context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync))
            .Select(c => (Name: (string)c.GetArguments()[0]!, Input: c.GetArguments()[1]))
            .Single();
        Assert.Equal(nameof(IdentifyCustomer), identifyInput.Name);
        Assert.Equal(new IdentifyCustomerInput("ada@example.com"), identifyInput.Input);

        var childInput = context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallChildWorkflowAsync))
            .Select(c => (MeteredActivityWorkflowInput)c.GetArguments()[1]!)
            .Single();
        Assert.Equal("cus_1", childInput.CustomerId);
        Assert.Equal("cus_1", childInput.ActivityInput.CustomerId);
        Assert.Equal(["one", "two"], childInput.ActivityInput.Prompts);
    }

    [Fact]
    public async Task RunAsync_WhenCustomerNotFound_FailsWithoutCallingChildWorkflow()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<IdentifyCustomerOutput>(
                Arg.Is(nameof(IdentifyCustomer)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(new IdentifyCustomerOutput("", false, "No matching customer found.")));

        var result = await new MeteringDemoWorkflow().RunAsync(context, Input);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Response);
        Assert.Equal("Failed to identify customer.", result.Message);
        Assert.DoesNotContain(
            context.ReceivedCalls(),
            c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallChildWorkflowAsync));
    }
}
