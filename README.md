# Dapr Workflow with Stripe

This repo contains two Dapr applications that demonstrate how to use the [Dapr Workflow](https://docs.dapr.io/developing-applications/building-blocks/workflow/workflow-overview/) API to write workflows as code to orchestrate calls to other services that include Stripe.

For instance you are building a SaaS product that calls out to LLM providers and you want to implement [usage based billing](https://stripe.com/en-nl/billing/usage-based-billing) with Stripe for the calls being made to the LLM provider.

---

The `SetupStripeWorkflowApp` demonstrates how to use Dapr Workflow to orchestrate calls to the Stripe API to create a customer, product, price, subscription, and meter.

```mermaid
flowchart LR
    START((Start))
    END((END))
    A[Create
    Customer]
    B[Create
    Meter]
    subgraph for each ProductPrice
        C[Create
        Product]
        D[Create
        Price]
        E[Create
        Subscription]
    end
    START --> A
    A --> B
    B --> C
    C --> D
    D --> E
    E --> END
```


The `MeteringDemoWorkflowApp` demonstrates how to use Dapr Workflow to orchestrate a call to a child workflow that contains two activities:

- CallLLM: calls an LLM using the Dapr Conversation API
- CreteMeterEvent: creates a Stripe meter event

```mermaid
flowchart LR
    START((Start))
    END((END))
    A[Identify
    Customer]
    B[Call Metered
    Activity Child Workflow]
    subgraph Child Workflow
        C[CallLLM]
        subgraph for each LLM Result
            D[Create
            MeterEvent]
        end
    end
    START --> A
    A --> B
    B --> C
    C --> D
    D --> END
```

## Running locally

### 1a. Pre-requisites to use this repo with the devcontainer

- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [VSCode](https://code.visualstudio.com/)
- [DevContainers](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers) Extension for VSCode

The devcontainer configuration that is included in this repo contains the .NET 10 SDK, installs the Dapr CLI, and initializes Dapr with runtime 1.19.2.

### 1b. Pre-requisites to use this repo without a devcontainer

- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Dapr CLI](https://docs.dapr.io/getting-started/install-dapr-cli/) v1.19.1 or higher, with Dapr runtime 1.19.2.
  - If you already initialized an older Dapr version, remove it first:

    ```bash
    dapr uninstall
    ```

  - Initialize Dapr with the runtime version this demo is tested with (Docker needs to be running):

    ```bash
    dapr init --runtime-version 1.19.2
    ```

  - Check the versions. The output should show `Runtime version: 1.19.2`:

    ```bash
    dapr --version
    ```

### 1c. Accounts required

To run this demo end-to-end you need accounts for:
- [Stripe](https://stripe.com/)
- [Anthropic](https://anthropic.com/)

### 2. Create a Stripe API key and set it as a secret

See the Stripe [docs](https://docs.stripe.com/keys) on how to generate an API key.

The `SetupStripeWorkflowApp` uses the Dapr Secrets API and to read the Stripe key from a local file named `secrets.json`.

Rename the `secrets.json.temp` file located in the Resources folder to `secrets.json` and add the Stripe API key to the `stripeKey` field.

```bash
{
    "stripeKey": "sk_test_***",
    "anthropicKey" : "placeholder"
}
```

> Both applications load every component in the Resources folder, including the Anthropic conversation component. Dapr 1.19 stops with an error at startup when `anthropicKey` is empty, so leave a placeholder value in until you add the real key in step 5.

### 3. Run the `SetupStripeWorkflowApp` application

Open a terminal in the root of the repository and start the `SetupStripeWorkflowApp` application using the Dapr CLI:

```bash
dapr run --app-id setup-app --resources-path ./Resources --app-port 5253 --dapr-http-port 3516 -- dotnet run --project ./SetupStripeWorkflowApp/
```

## 4. Starting the `SetupStripeWorkflow`

If you're using the devcontainer, open the [setupstripe.http](setupstripe.http) file and use the REST Client extension to make a request to the `SetupStripeWorkflowApp`.

Once you've made the request and verified the workflow has completed successfully, you can stop the `SetupStripeWorkflowApp`.

## 5. Create an API key for the Anthropic and set it as a secret

Log into Antropic and create a new [API key](https://console.anthropic.com/settings/keys).

Locate the `secrets.json` file in the Resources folder and add the Anthropic API key to the `anthropicKey` field.

```bash
{
    "stripeKey": "sk_test_***",
    "anthropicKey" : "sk-ant-api03-***"
}
```

## 6. Run the `MeteringDemoWorkflowApp` application

Open a terminal in the root of the repository and start the `MeteringDemoWorkflowApp` application using the Dapr CLI:

```bash
dapr run --app-id meter-app --resources-path ./Resources --app-port 5255 --dapr-http-port 3518 -- dotnet run --project ./MeteringDemoWorkflowApp/
```

## 7. Starting the `MeteredActivityWorkflow`

If you're using the devcontainer, open the [meterdemo.http](meterdemo.http) file and use the REST Client extension to make a request to the `MeteredActivityWorkflowApp`.

Once you've made the request and verified the workflow has completed successfully, you can stop the `MeteredActivityWorkflowApp`.

## Inspect the workflows with the Dapr Dev Dashboard

The [Dapr Dev Dashboard](https://github.com/diagridio/dev-dashboard) is a local dev tool that shows the Dapr apps running on your machine. Look at the `SetupStripeWorkflow` or the `MeteredActivityWorkflow` you just started, its activities and their inputs and outputs.

Install it on macOS or Linux:

```sh
curl -sSL https://raw.githubusercontent.com/diagridio/dev-dashboard/main/scripts/install.sh | sh
```

Or on Windows (PowerShell):

```powershell
iwr -useb https://raw.githubusercontent.com/diagridio/dev-dashboard/main/scripts/install.ps1 | iex
```

Start it while the demo is running:

```sh
diagrid-dev-dashboard
```

It opens your browser at `http://localhost:9090`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/workflow-overview-dark.png">
  <img alt="Dapr Dev Dashboard: workflow overview" src="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/workflow-overview-light.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/workflow-detail-dark.png">
  <img alt="Dapr Dev Dashboard: workflow detail" src="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/workflow-detail-light.png">
</picture>


## Running the tests

The unit tests don't need Stripe, Anthropic or Dapr to be running:

```bash
dotnet test tests/SetupStripeWorkflowApp.Tests
dotnet test tests/MeteringDemoWorkflowApp.Tests
```
