using Dapr.AI.Conversation;
using Dapr.AI.Conversation.ConversationRoles;
using Dapr.Workflow;
using MeteringDemoWorkflowApp;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
using DaprGrpc = Dapr.Client.Autogen.Grpc.v1.Dapr;

namespace MeteringDemoWorkflowApp.Tests;

public class CallLLMTests
{
    // DaprConversationClient is abstract but has no parameterless constructor.
    private static DaprConversationClient CreateClient() =>
        Substitute.For<DaprConversationClient>(Substitute.For<DaprGrpc.DaprClient>(), new HttpClient(), null);

    private static ConversationResponse Respond(params string[] answers) =>
        new(
            answers
                .Select(a => new ConversationResponseResult(
                    [new ConversationResultChoice(null, 0, new ResultMessage(a))]))
                .ToList(),
            ConversationId: "conv-1");

    private static CallLLM CreateActivity(DaprConversationClient client) =>
        new(client, NullLoggerFactory.Instance);

    [Fact]
    public async Task RunAsync_SendsEachPromptAsScrubbedUserInputAndReturnsTheCannedAnswers()
    {
        var client = CreateClient();
        IReadOnlyList<ConversationInput>? sent = null;
        ConversationOptions? sentOptions = null;
        client.ConverseAsync(
                Arg.Do<IReadOnlyList<ConversationInput>>(i => sent = i),
                Arg.Do<ConversationOptions>(o => sentOptions = o),
                Arg.Any<CancellationToken>())
            .Returns(Respond("answer one", "answer two"));

        var result = await CreateActivity(client).RunAsync(
            Substitute.For<WorkflowActivityContext>(),
            new LLMInput(["first prompt", "second prompt"], "cus_1"));

        Assert.True(result.IsSuccess);
        Assert.Equal(["answer one", "answer two"], result.Response);

        Assert.Equal(Constants.CONVERSATION_COMPONENT, sentOptions!.ConversationComponentId);
        Assert.NotNull(sent);
        Assert.Equal(2, sent!.Count);
        Assert.All(sent, i => Assert.True(i.ScrubPII));
        Assert.Equal(
            ["first prompt", "second prompt"],
            sent.Select(i => Assert.Single(i.Messages).Content.Single().Text));
    }

    [Fact]
    public async Task RunAsync_WithNoOutputs_ReturnsEmptyResponse()
    {
        var client = CreateClient();
        client.ConverseAsync(
                Arg.Any<IReadOnlyList<ConversationInput>>(),
                Arg.Any<ConversationOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Respond());

        var result = await CreateActivity(client).RunAsync(
            Substitute.For<WorkflowActivityContext>(), new LLMInput([], "cus_1"));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Response);
    }
}
