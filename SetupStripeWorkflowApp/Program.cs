using Dapr.Workflow;
using Microsoft.AspNetCore.Http.HttpResults;
using WorkflowApp.SetupStripe;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDaprClient();
builder.Services.AddDaprWorkflow(_ => { });
var app = builder.Build();

app.MapPost("/setupstripe", async (
    SetupStripeInput input
    ) => {
        
        var workflowClient = app.Services.GetRequiredService<DaprWorkflowClient>();

        var instanceId = await workflowClient.ScheduleNewWorkflowAsync(
            nameof(SetupStripeWorkflow),
            input: input);

    return Results.Accepted(instanceId);
    });

app.Run();