using Dapr.Workflow;
using MeteringDemoWorkflowApp;
using NSubstitute;
using Xunit;

namespace MeteringDemoWorkflowApp.Tests;

public class MeteredActivityWorkflowTests
{
    [Fact]
    public async Task RunAsync_CallsLlmOnceThenCreatesOneMeterEventPerPrompt()
    {
        var llmOutput = new LLMOutput(["a", "b", "c"], true);
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<LLMOutput>(
                Arg.Is(nameof(CallLLM)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(llmOutput));
        context.CallActivityAsync<CreateMeterEventOutput>(
                Arg.Is(nameof(CreateMeterEvent)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(new CreateMeterEventOutput(true)));

        var llmInput = new LLMInput(["p1", "p2", "p3"], "cus_1");
        var result = await new MeteredActivityWorkflow().RunAsync(
            context, new MeteredActivityWorkflowInput("cus_1", llmInput));

        Assert.Equal(new MeteredActivityWorkflowOutput(llmOutput, true), result);

        var calls = context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync))
            .Select(c => (Name: (string)c.GetArguments()[0]!, Input: c.GetArguments()[1]))
            .ToList();
        Assert.Equal(
            [nameof(CallLLM), nameof(CreateMeterEvent), nameof(CreateMeterEvent), nameof(CreateMeterEvent)],
            calls.Select(c => c.Name));
        Assert.Same(llmInput, calls[0].Input);
        Assert.All(calls.Skip(1), c => Assert.Equal(new CreateMeterEventInput("cus_1"), c.Input));
    }

    [Fact]
    public async Task RunAsync_WithoutPrompts_CreatesNoMeterEvents()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<LLMOutput>(
                Arg.Is(nameof(CallLLM)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(new LLMOutput([], true)));

        var result = await new MeteredActivityWorkflow().RunAsync(
            context, new MeteredActivityWorkflowInput("cus_1", new LLMInput([], "cus_1")));

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(
            context.ReceivedCalls(),
            c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync)
                 && (string)c.GetArguments()[0]! == nameof(CreateMeterEvent));
    }
}
