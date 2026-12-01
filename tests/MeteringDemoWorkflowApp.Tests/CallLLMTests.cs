using Dapr.AI.Conversation;
using Dapr.Client.Autogen.Grpc.v1;
using Dapr.Workflow;
using Grpc.Core;
using MeteringDemoWorkflowApp;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
using DaprGrpc = Dapr.Client.Autogen.Grpc.v1.Dapr;

namespace MeteringDemoWorkflowApp.Tests;

// DaprConversationClient is sealed, so it is built on top of a substituted generated gRPC
// client. The canned LLM answers come back as a ConversationResponse.
public class CallLLMTests
{
    private static AsyncUnaryCall<ConversationResponse> Respond(params string[] answers)
    {
        var response = new ConversationResponse();
        foreach (var answer in answers)
        {
            response.Outputs.Add(new ConversationResult { Result = answer });
        }

        return new AsyncUnaryCall<ConversationResponse>(
            Task.FromResult(response),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => [],
            () => { });
    }

    private static (CallLLM Activity, DaprGrpc.DaprClient Grpc) CreateActivity()
    {
        var grpc = Substitute.For<DaprGrpc.DaprClient>();
        var client = new DaprConversationClient(grpc, new HttpClient(), null);
        return (new CallLLM(client, NullLoggerFactory.Instance), grpc);
    }

    [Fact]
    public async Task RunAsync_SendsEachPromptAsScrubbedInputAndReturnsTheCannedAnswers()
    {
        var (activity, grpc) = CreateActivity();
        ConversationRequest? sent = null;
        grpc.ConverseAlpha1Async(
                Arg.Do<ConversationRequest>(r => sent = r),
                Arg.Any<CallOptions>())
            .Returns(Respond("answer one", "answer two"));

        var result = await activity.RunAsync(
            Substitute.For<WorkflowActivityContext>(),
            new LLMInput(["first prompt", "second prompt"], "cus_1"));

        Assert.True(result.IsSuccess);
        Assert.Equal(["answer one", "answer two"], result.Response);

        Assert.NotNull(sent);
        Assert.Equal(Constants.CONVERSATION_COMPONENT, sent!.Name);
        Assert.Equal(["first prompt", "second prompt"], sent.Inputs.Select(i => i.Content));
        Assert.All(sent.Inputs, i => Assert.True(i.ScrubPII));
    }

    [Fact]
    public async Task RunAsync_WithNoOutputs_ReturnsEmptyResponse()
    {
        var (activity, grpc) = CreateActivity();
        grpc.ConverseAlpha1Async(Arg.Any<ConversationRequest>(), Arg.Any<CallOptions>())
            .Returns(Respond());

        var result = await activity.RunAsync(
            Substitute.For<WorkflowActivityContext>(), new LLMInput([], "cus_1"));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Response);
    }
}
