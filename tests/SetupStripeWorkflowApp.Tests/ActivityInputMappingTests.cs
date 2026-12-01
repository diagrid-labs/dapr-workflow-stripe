using System.Reflection;
using Stripe;
using Stripe.Billing;
using WorkflowApp.SetupStripe;
using Xunit;

namespace SetupStripeWorkflowApp.Tests;

// The activities call Stripe's concrete services (CustomerService, ...) which can't be
// substituted, so only the mapping from activity input to Stripe options is tested.
// GetCreateOptions is private static in each activity, hence the reflection.
public class ActivityInputMappingTests
{
    private static T GetCreateOptions<T>(Type activity, object input) =>
        (T)activity.GetMethod("GetCreateOptions", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [input])!;

    [Fact]
    public void CreateCustomer_MapsNameAndEmail()
    {
        var options = GetCreateOptions<CustomerCreateOptions>(
            typeof(CreateCustomer), new CreateCustomerInput("Ada", "ada@example.com"));

        Assert.Equal("Ada", options.Name);
        Assert.Equal("ada@example.com", options.Email);
    }

    [Fact]
    public void CreateProduct_MapsName()
    {
        var options = GetCreateOptions<ProductCreateOptions>(
            typeof(CreateProduct), new CreateProductInput("Basic"));

        Assert.Equal("Basic", options.Name);
    }

    [Fact]
    public void CreateMeter_MapsNamesAndFixedAggregation()
    {
        var options = GetCreateOptions<MeterCreateOptions>(
            typeof(CreateMeter), new CreateMeterInput("Calculations", "calculation_executed"));

        Assert.Equal("Calculations", options.DisplayName);
        Assert.Equal("calculation_executed", options.EventName);
        Assert.Equal("sum", options.DefaultAggregation.Formula);
        Assert.Equal("value", options.ValueSettings.EventPayloadKey);
        Assert.Equal("by_id", options.CustomerMapping.Type);
        Assert.Equal("stripe_customer_id", options.CustomerMapping.EventPayloadKey);
    }

    [Fact]
    public void CreatePrice_MapsMeteredMonthlyPriceInUsd()
    {
        var options = GetCreateOptions<PriceCreateOptions>(
            typeof(CreatePrice), new CreatePriceInput("basic-key", "mtr_1", "prod_1", 1.5m));

        Assert.Equal("basic-key", options.LookupKey);
        Assert.Equal("prod_1", options.Product);
        Assert.Equal(1.5m, options.UnitAmountDecimal);
        Assert.Equal("usd", options.Currency);
        Assert.Equal("per_unit", options.BillingScheme);
        Assert.Equal("mtr_1", options.Recurring.Meter);
        Assert.Equal("metered", options.Recurring.UsageType);
        Assert.Equal("month", options.Recurring.Interval);
        Assert.Equal(1, options.Recurring.IntervalCount);
        Assert.Equal(10, options.TransformQuantity.DivideBy);
        Assert.Equal("up", options.TransformQuantity.Round);
    }

    [Fact]
    public void CreateSubscription_MapsCustomerAndSinglePriceItem()
    {
        var options = GetCreateOptions<SubscriptionCreateOptions>(
            typeof(CreateSubscription), new CreateSubscriptionInput("cus_1", "price_1"));

        Assert.Equal("cus_1", options.Customer);
        var item = Assert.Single(options.Items);
        Assert.Equal("price_1", item.Price);
    }
}
