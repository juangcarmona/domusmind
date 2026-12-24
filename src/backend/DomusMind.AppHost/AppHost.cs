using Microsoft.Extensions.Configuration;
var builder = DistributedApplication.CreateBuilder(args);
var apiPort = builder.Configuration.GetValue("AppHost:ApiPort", 52250);
var webPort = builder.Configuration.GetValue("AppHost:WebPort", 61546);
var keycloakPort = builder.Configuration.GetValue("AppHost:KeycloakPort", 8180);
var inboxProvider = builder.Configuration["Inbox:Interpreter:Provider"] ?? "Ollama";

// Development credentials: generated once, kept in the AppHost user secrets, never written to the repository.
ParameterDefault Generated(int minLength = 24) => new GenerateParameterDefault { MinLength = minLength, Special = false };
var postgresPassword = builder.AddParameter("postgres-password", Generated(), secret: true, persist: true);
var corePassword = builder.AddParameter("domusmind-core-password", Generated(), secret: true, persist: true);
var agentsPassword = builder.AddParameter("domusmind-agents-password", Generated(), secret: true, persist: true);
var removalsPassword = builder.AddParameter("domusmind-removals-password", Generated(), secret: true, persist: true);
// ADR-0022 decision 3: the agents host's client credentials and the work-token key live in the core and the host only.
var agentsClientSecret = builder.AddParameter("agents-client-secret", Generated(), secret: true, persist: true);
var agentsWorkTokenKey = builder.AddParameter("agents-work-token-key", Generated(48), secret: true, persist: true);
// ADR-0028: the development model endpoint is a stub; its key is only shared between the stub and the core.
var stubApiKey = builder.AddParameter("model-stub-api-key", Generated(), secret: true, persist: true);

// ADR-0017: one server, one database and one role per program. The pgvector image carries the vector extension for the
// core database; infra/dev-postgres creates the roles and databases when the data directory is first initialised.
var devPostgres = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "../../../infra/dev-postgres"));
var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithImage("pgvector/pgvector")
    .WithImageTag("1.0.0-pg17")
    .WithPgAdmin(pgAdmin => pgAdmin.WithHostPort(builder.Configuration.GetValue("AppHost:PgAdminPort", 5050)))
    .WithBindMount(Path.Combine(devPostgres, "init.sh"), "/docker-entrypoint-initdb.d/10-init.sh", isReadOnly: true)
    .WithBindMount(Path.Combine(devPostgres, "init.sql"), "/dev-postgres/init.sql", isReadOnly: true)
    .WithEnvironment("DOMUSMIND_CORE_PASSWORD", corePassword)
    .WithEnvironment("DOMUSMIND_AGENTS_PASSWORD", agentsPassword)
    .WithEnvironment("DOMUSMIND_REMOVALS_PASSWORD", removalsPassword);
if (builder.Configuration.GetValue("AppHost:PersistData", true))
    postgres = postgres.WithDataVolume("domusmind-pgvector-17");

var domusmindDb = postgres.AddDatabase("domusmind");
var agentsDb = postgres.AddDatabase("agents");
// ADR-0027: the removal ledger has a database and a role of its own. In development it shares the server; production keeps it on a separate cluster.
var removalsDb = postgres.AddDatabase("removals");

ReferenceExpression ConnectionString(string role, ParameterResource password, string database) =>
    ReferenceExpression.Create(
        $"Host={postgres.Resource.PrimaryEndpoint.Property(EndpointProperty.Host)};Port={postgres.Resource.PrimaryEndpoint.Property(EndpointProperty.Port)};Username={role};Password={password};Database={database}");

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.8.1")
    .WithArgs("start-dev", "--import-realm")
    .WithHttpEndpoint(port: keycloakPort, targetPort: 8080)
    .WithHttpHealthCheck("/realms/domusmind-dev/.well-known/openid-configuration")
    .WithBindMount(Path.GetFullPath("../../../infra/keycloak-dev"), "/opt/keycloak/data/import", isReadOnly: true)
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "dev-admin")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", "dev-admin-only");

// ADR-0028: a stub answers where no model runs. It is selected by the core's Models:Endpoints, never by the host.
var modelStub = builder.AddDotnetProject("model-stub", "../DomusMind.Dev.ModelStub/DomusMind.Dev.ModelStub.csproj")
    .WithHttpEndpoint(env: "ASPNETCORE_HTTP_PORTS")
    .WithHttpHealthCheck("/health")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Telegram__Enabled", "false")
    .WithEnvironment("Stub__ApiKey", stubApiKey);

var api = builder.AddDotnetProject("api", "../DomusMind.Api/DomusMind.Api.csproj")
    .WithEnvironment("ConnectionStrings__domusmind", ConnectionString("domusmind_core", corePassword.Resource, "domusmind"))
    .WithEnvironment("ConnectionStrings__removals", ConnectionString("domusmind_removals", removalsPassword.Resource, "removals"))
    .WaitFor(domusmindDb)
    .WaitFor(removalsDb)
    .WaitFor(keycloak)
    .WaitFor(modelStub)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Agents__ClientId", "agents-host")
    .WithEnvironment("Agents__ClientSecret", agentsClientSecret)
    .WithEnvironment("Agents__WorkTokenKey", agentsWorkTokenKey)
    .WithEnvironment("Models__Endpoints__0__Name", "dev-stub")
    .WithEnvironment("Models__Endpoints__0__BaseUrl", ReferenceExpression.Create($"{modelStub.GetEndpoint("http")}/v1"))
    .WithEnvironment("Models__Endpoints__0__ApiKey", stubApiKey)
    .WithEnvironment("Models__Endpoints__0__Kind", "Local")
    .WithEnvironment("Models__Endpoints__0__IsStub", "true")
    .WithEnvironment("Models__Endpoints__0__Models__0", "dev-stub-1")
    // A development start never receives Telegram updates or calls Telegram (see docs/devops.md).
    .WithEnvironment("Telegram__Enabled", "false")
    .WithEnvironment("Bff__Enabled", "true")
    .WithEnvironment("Bff__Authority", "http://localhost:" + keycloakPort + "/realms/domusmind-dev")
    .WithEnvironment("Bff__ClientId", "domusmind-dev")
    .WithEnvironment("Bff__TestUsers__00000000-0000-0000-0000-0000000000b1", "admin@domusmind.local")
    .WithEnvironment("Bff__TestUsers__00000000-0000-0000-0000-0000000000b2", "member@domusmind.local")
    .WithEnvironment("Bff__SeededTestUsers__0", "member@domusmind.local")
    .WithEnvironment("Bff__SessionLifetimeSeconds", builder.Configuration["Bff:SessionLifetimeSeconds"] ?? "1800")
    .WithEnvironment("ReverseProxy__KnownProxies__0", "127.0.0.1")
    .WithEnvironment("ReverseProxy__KnownProxies__1", "::1")
    .WithEnvironment("ReverseProxy__AllowedHosts__0", "localhost:61546")
    .WithEnvironment("Inbox__Interpreter__Provider", inboxProvider)
    .WithEnvironment("Inbox__Interpreter__Endpoint", builder.Configuration["Inbox:Interpreter:Endpoint"] ?? "")
    .WithEnvironment("Inbox__Interpreter__Model", builder.Configuration["Inbox:Interpreter:Model"] ?? "")
    .WithEnvironment("Inbox__Interpreter__ApiKey", builder.Configuration["Inbox:Interpreter:ApiKey"] ?? "")
    .WithEnvironment("DevelopmentTelemetry__OutboundProbeUrl", "http://localhost:61546/")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = apiPort;
    });

// The agents host (ADR-0022) knows the core and its own database only; the model endpoint is the core's choice.
var agentsHost = builder.AddDotnetProject("agents-host", "../DomusMind.Agents.Host/DomusMind.Agents.Host.csproj")
    .WithHttpEndpoint(env: "ASPNETCORE_HTTP_PORTS")
    .WithHttpHealthCheck("/health")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Telegram__Enabled", "false")
    .WithEnvironment("ConnectionStrings__agents", ConnectionString("domusmind_agents", agentsPassword.Resource, "agents"))
    .WithEnvironment("Core__BaseUrl", api.GetEndpoint("http"))
    .WithEnvironment("Core__ClientId", "agents-host")
    .WithEnvironment("Core__ClientSecret", agentsClientSecret)
    .WaitFor(agentsDb)
    .WaitFor(api);

// Opt-in (AppHost:StartOllama=true): the Ollama image and model are several gigabytes, and the Ollama integration was never
// run under Aspire 17 as the default start. The default start does not need them; the stub answers agent requests.
if (inboxProvider == "Ollama" && builder.Configuration.GetValue("AppHost:StartOllama", false))
{
    var ollama = builder.AddOllama("ollama").WithImageTag("0.40.6").WithDataVolume();
    var inboxModel = ollama.AddModel(builder.Configuration["Inbox:Interpreter:Model"] ?? "llama3.2:3b");
    api = api.WithReference(inboxModel).WaitFor(inboxModel);

    // Optional: let the core also offer the local Ollama server as a model endpoint (set AppHost:AgentsOllamaModel).
    if (builder.Configuration["AppHost:AgentsOllamaModel"] is { Length: > 0 } agentsModel)
    {
        api.WithEnvironment("Models__Endpoints__1__Name", "dev-ollama")
            .WithEnvironment("Models__Endpoints__1__BaseUrl", ReferenceExpression.Create($"{ollama.GetEndpoint("http")}/v1"))
            .WithEnvironment("Models__Endpoints__1__ApiKey", "ollama")
            .WithEnvironment("Models__Endpoints__1__Kind", "Local")
            .WithEnvironment("Models__Endpoints__1__Models__0", agentsModel);
        agentsHost.WithEnvironment("Agents__Model", agentsModel);
    }
}

builder.AddViteApp("web-app", "../../web/app")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_AUTH_MODE", "oidc-bff")
    .WithHttpHealthCheck("/")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = webPort;
    });

builder.Build().Run();

public partial class Program;
