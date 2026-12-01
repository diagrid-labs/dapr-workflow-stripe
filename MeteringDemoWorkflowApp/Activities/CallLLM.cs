using System.Net.Mime;
using Dapr.AI.Conversation;
using Dapr.AI.Conversation.ConversationRoles;
using Dapr.Workflow;
using Microsoft.AspNetCore.Identity;

namespace MeteringDemoWorkflowApp
{
    public class CallLLM : WorkflowActivity<LLMInput, LLMOutput>
    {
        private readonly ILogger _logger;
        private readonly DaprConversationClient _conversationClient;

        public CallLLM(DaprConversationClient conversationClient, ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<CallLLM>();
            _conversationClient = conversationClient;
        }

        public override async Task<LLMOutput> RunAsync(WorkflowActivityContext context, LLMInput input)
        {
            _logger.LogInformation("Calling LLM with {Prompts} prompt(s).", input.Prompts.Length);
            var conversationInputs = new List<ConversationInput>();
            foreach (var prompt in input.Prompts)
            {
                conversationInputs.Add(new ConversationInput(
                    [new UserMessage { Content = [new MessageContent(prompt)] }],
                    ScrubPII: true));
            }
            
            var conversationResponse = await _conversationClient.ConverseAsync(
                conversationInputs,
                new ConversationOptions(Constants.CONVERSATION_COMPONENT));

           return new LLMOutput(
               conversationResponse.Outputs.Select(o => o.Choices.FirstOrDefault()?.Message.Content ?? string.Empty),
               IsSuccess: true);
        }
    }

    public record LLMInput(string[] Prompts, string CustomerId);
    public record LLMOutput(IEnumerable<string> Response, bool IsSuccess, string Message = "");
}