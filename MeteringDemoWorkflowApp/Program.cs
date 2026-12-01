using Dapr.AI.Conversation;
using Dapr.AI.Conversation.Extensions;
using Dapr.Workflow;
using MeteringDemoWorkflowApp;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDaprClient();
builder.Services.AddDaprConversationClient();
builder.Services.AddDaprWorkflow(_ => { });
var app = builder.Build();

app.MapPost("/run", async (
    MeteringDemoInput input
    ) => {
        
        var workflowClient = app.Services.GetRequiredService<DaprWorkflowClient>();

        var instanceId = await workflowClient.ScheduleNewWorkflowAsync(
            nameof(MeteringDemoWorkflow),
            input: input);

    return Results.Accepted(instanceId);
    });

app.Run();