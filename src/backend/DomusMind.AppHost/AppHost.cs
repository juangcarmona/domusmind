using Microsoft.Extensions.Configuration;
var builder = DistributedApplication.CreateBuilder(args);
var apiPort = builder.Configuration.GetValue("AppHost:ApiPort", 52250);
var webPort = builder.Configuration.GetValue("AppHost:WebPort", 61546);
var keycloakPort = builder.Configuration.GetValue("AppHost:KeycloakPort", 8180);
var inboxProvider = builder.Configuration["Inbox:Interpreter:Provider"] ?? "Ollama";

// Development credentials: generated once, kept in the AppHost user secrets, never written to the repository.
ParameterDefault Generated() => new GenerateParameterDefault { MinLength = 24, Special = false };
var postgresPassword = builder.AddParameter("postgres-password", Generated(), secret: true, persist: true);
var corePassword = builder.AddParameter("domusmind-core-password", Generated(), secret: true, persist: true);
var agentsPassword = builder.AddParameter("domusmind-agents-password", Generated(), secret: true, persist: true);

// ADR-0017: one server, one database and one role per program. The pgvector image carries the vector extension for the
// core database; infra/dev-postgres creates the roles and databases when the data directory is first initialised.
var devPostgres = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "../../../infra/dev-postgres"));
var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithImage("pgvector/pgvector")
    .WithImageTag("pg17")
    .WithPgAdmin(pgAdmin => pgAdmin.WithHostPort(builder.Configuration.GetValue("AppHost:PgAdminPort", 5050)))
    .WithBindMount(Path.Combine(devPostgres, "init.sh"), "/docker-entrypoint-initdb.d/10-init.sh", isReadOnly: true)
    .WithBindMount(Path.Combine(devPostgres, "init.sql"), "/dev-postgres/init.sql", isReadOnly: true)
    .WithEnvironment("DOMUSMIND_CORE_PASSWORD", corePassword)
    .WithEnvironment("DOMUSMIND_AGENTS_PASSWORD", agentsPassword);
if (builder.Configuration.GetValue("AppHost:PersistData", true))
    postgres = postgres.WithDataVolume("domusmind-pgvector-17");

var domusmindDb = postgres.AddDatabase("domusmind");
var agentsDb = postgres.AddDatabase("agents");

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

var api = builder.AddDotnetProject("api", "../DomusMind.Api/DomusMind.Api.csproj")
    .WithEnvironment("ConnectionStrings__domusmind", ConnectionString("domusmind_core", corePassword.Resource, "domusmind"))
    .WaitFor(domusmindDb)
    .WaitFor(keycloak)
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

if (inboxProvider == "Ollama")
{
    var ollama = builder.AddOllama("ollama").WithImageTag("0.40.6").WithDataVolume();
    var inboxModel = ollama.AddModel(builder.Configuration["Inbox:Interpreter:Model"] ?? "llama3.2:3b");
    api = api.WithReference(inboxModel).WaitFor(inboxModel);
}

builder.AddViteApp("web-app", "../../web/app")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_AUTH_MODE", "oidc-bff")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = webPort;
    });

builder.Build().Run();

public partial class Program;
