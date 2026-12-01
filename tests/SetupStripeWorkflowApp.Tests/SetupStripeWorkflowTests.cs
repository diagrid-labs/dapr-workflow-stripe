using Dapr.Workflow;
using NSubstitute;
using WorkflowApp.SetupStripe;
using Xunit;

namespace SetupStripeWorkflowApp.Tests;

public class SetupStripeWorkflowTests
{
    private static readonly SetupStripeInput Input = new(
        CustomerName: "Ada",
        CustomerEmail: "ada@example.com",
        ProductPrices:
        [
            new ProductPrice("Basic", "basic-key", 1.5m),
            new ProductPrice("Pro", "pro-key", 3m),
        ],
        MeterName: "Calculations",
        MeterEventName: "calculation_executed");

    private static WorkflowContext CreateContext(
        CreateCustomerOutput? customer = null,
        CreateMeterOutput? meter = null)
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<CreateCustomerOutput>(
                Arg.Is(nameof(CreateCustomer)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(customer ?? new CreateCustomerOutput("cus_1", true)));
        context.CallActivityAsync<CreateMeterOutput>(
                Arg.Is(nameof(CreateMeter)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(meter ?? new CreateMeterOutput("mtr_1", true)));
        context.CallActivityAsync<CreateProductOutput>(
                Arg.Is(nameof(CreateProduct)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => Task.FromResult(
                new CreateProductOutput($"prod_{((CreateProductInput)call.ArgAt<object?>(1)!).Name}", true)));
        context.CallActivityAsync<CreatePriceOutput>(
                Arg.Is(nameof(CreatePrice)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => Task.FromResult(
                new CreatePriceOutput($"price_{((CreatePriceInput)call.ArgAt<object?>(1)!).LookupKey}", true)));
        context.CallActivityAsync<CreateSubscriptionOutput>(
                Arg.Is(nameof(CreateSubscription)), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult(new CreateSubscriptionOutput("sub_1", true)));
        return context;
    }

    private static List<(string Name, object? Input)> ActivityCalls(WorkflowContext context) =>
        context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync))
            .Select(c => (Name: (string)c.GetArguments()[0]!, Input: c.GetArguments()[1]))
            .ToList();

    [Fact]
    public async Task RunAsync_CallsActivitiesInOrderAndThreadsOutputsThrough()
    {
        var context = CreateContext();

        var result = await new SetupStripeWorkflow().RunAsync(context, Input);

        Assert.Equal(new SetupStripeOutput(IsSuccess: true), result);

        var calls = ActivityCalls(context);
        Assert.Equal(
            [
                nameof(CreateCustomer), nameof(CreateMeter),
                nameof(CreateProduct), nameof(CreatePrice), nameof(CreateSubscription),
                nameof(CreateProduct), nameof(CreatePrice), nameof(CreateSubscription),
            ],
            calls.Select(c => c.Name));

        Assert.Equal(new CreateCustomerInput("Ada", "ada@example.com"), calls[0].Input);
        Assert.Equal(new CreateMeterInput("Calculations", "calculation_executed"), calls[1].Input);

        Assert.Equal(new CreateProductInput("Basic"), calls[2].Input);
        Assert.Equal(new CreatePriceInput("basic-key", "mtr_1", "prod_Basic", 1.5m), calls[3].Input);
        Assert.Equal(new CreateSubscriptionInput("cus_1", "price_basic-key"), calls[4].Input);

        Assert.Equal(new CreateProductInput("Pro"), calls[5].Input);
        Assert.Equal(new CreatePriceInput("pro-key", "mtr_1", "prod_Pro", 3m), calls[6].Input);
        Assert.Equal(new CreateSubscriptionInput("cus_1", "price_pro-key"), calls[7].Input);
    }

    [Fact]
    public async Task RunAsync_StopsAfterCustomerFailure()
    {
        var context = CreateContext(customer: new CreateCustomerOutput("", false, "boom"));

        var result = await new SetupStripeWorkflow().RunAsync(context, Input);

        Assert.Equal(new SetupStripeOutput(false, nameof(CreateCustomer), "boom"), result);
        Assert.Equal([nameof(CreateCustomer)], ActivityCalls(context).Select(c => c.Name));
    }

    [Fact]
    public async Task RunAsync_StopsAfterMeterFailure()
    {
        var context = CreateContext(meter: new CreateMeterOutput("", false, "no meter"));

        var result = await new SetupStripeWorkflow().RunAsync(context, Input);

        Assert.Equal(new SetupStripeOutput(false, nameof(CreateMeter), "no meter"), result);
        Assert.Equal(
            [nameof(CreateCustomer), nameof(CreateMeter)],
            ActivityCalls(context).Select(c => c.Name));
    }

    [Fact]
    public async Task RunAsync_WithoutProductPrices_OnlyCreatesCustomerAndMeter()
    {
        var context = CreateContext();

        var result = await new SetupStripeWorkflow().RunAsync(context, Input with { ProductPrices = [] });

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [nameof(CreateCustomer), nameof(CreateMeter)],
            ActivityCalls(context).Select(c => c.Name));
    }
}
