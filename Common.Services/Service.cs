using Common.Services.Authentication;
using Common.Services.Events;
using Common.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace Common.Services;

/// <summary>
/// Base class for every Tranga service entrypoint. Builds the <see cref="WebApplicationBuilder"/>, wires up CORS/OpenAPI/Scalar
/// and RabbitMQ (skipped during OpenAPI spec generation, see <see cref="Common.Settings.Constants.OpenApiDocumentationRun"/>),
/// and exposes <see cref="SetupWebApplication{TEndpointsBuilder}"/> for the concrete service to register its endpoints.
/// </summary>
public abstract class Service : IAsyncDisposable
{
    /// <summary>The application builder used to configure services before <see cref="App"/> is built.</summary>
    protected WebApplicationBuilder Builder { get; init; }
    /// <summary>The built web application, available after <see cref="SetupWebApplication{TEndpointsBuilder}"/> has run.</summary>
    protected WebApplication App { get; set; }

    /// <summary>
    /// Creates the web application builder, configures RabbitMQ from the <c>RABBITMQ_*</c> environment variables
    /// (unless running in OpenAPI documentation mode), and sets up logging and service defaults.
    /// </summary>
    /// <param name="args">Command-line arguments passed to the service.</param>
    public Service(string[] args)
    {
        Builder = WebApplication.CreateBuilder(args).SetupWebApplicationBuilder();

        if (!Constants.OpenApiDocumentationRun)
        {
            string host = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ??
                          throw new Exception("Missing required EnvVar 'RABBITMQ_HOST'");
            int port = Environment.GetEnvironmentVariable("RABBITMQ_PORT") is { } val
                ? int.Parse(val)
                : throw new Exception("Missing required EnvVar 'RABBITMQ_PORT'");
            string user = Environment.GetEnvironmentVariable("RABBITMQ_USER") ??
                          throw new Exception("Missing required EnvVar 'RABBITMQ_USER'");
            string pass = ReadRabbitMqPassword(Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD"),
                Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD_FILE"));

            Builder.Services.AddRabbitMq(host, port, user, pass);
        }

        if (EnvVars.UseAuth)
            Builder.Services.AddTrangaAuthentication();

        Builder.Logging.ClearProviders();
        Builder.Logging.AddConsole();

        Builder.AddServiceDefaults();
    }

    /// <summary>The broker password: <c>RABBITMQ_PASSWORD</c>, or else the content of <c>RABBITMQ_PASSWORD_FILE</c>.</summary>
    internal static string ReadRabbitMqPassword(string? password, string? passwordFile) =>
        password ?? (passwordFile is not null
            ? File.ReadAllText(passwordFile).Trim()
            : throw new Exception("Missing required EnvVar 'RABBITMQ_PASSWORD' or 'RABBITMQ_PASSWORD_FILE'"));

    /// <summary>
    /// Builds the web application, configures permissive CORS, maps Aspire default endpoints, registers the service's
    /// endpoints via a new <typeparamref name="TEndpointsBuilder"/>, and enables HTTPS redirection and OpenAPI/Scalar docs.
    /// </summary>
    /// <typeparam name="TEndpointsBuilder">The concrete <see cref="EndpointsBuilder"/> that registers this service's routes.</typeparam>
    /// <param name="endpointsPrefix">Route prefix all of the service's endpoints are nested under.</param>
    protected void SetupWebApplication<TEndpointsBuilder>(string endpointsPrefix = "/") where TEndpointsBuilder : EndpointsBuilder, new()
    {
        // The OpenAPI document's default "servers" entry reflects wherever the request that fetched it landed -
        // under `aspire run` that's each service's own dev-loop tunnel host (aspire.dev.internal:...), not the
        // gateway. Since that's unreachable from a browser outside the dev loop, pin it to the gateway's public
        // route instead, so Scalar's "Test Request" (and the raw document) point somewhere that works. Just "/api":
        // every operation's path already carries the service's own endpointsPrefix (e.g. "/mangas/{mangaId}",
        // from the route group below), so prefixing the server with it too would double it up.
        Builder.Services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Servers = [new OpenApiServer { Url = "/api" }];
                return Task.CompletedTask;
            });

            // .RequireAuthorization() below doesn't get reflected into the OpenAPI document on its own - without
            // this, Scalar has no Authorization UI and "Test Request" always sends unauthenticated calls, which
            // 401 whenever UseAuth is on. Declare both schemes JwtAuthenticationExtensions actually accepts, and
            // attach the requirement only to operations that need it (endpoints under .AllowAnonymous(), like
            // Services.Auth's /status, /setup and /login, must stay uncredentialed here too).
            if (EnvVars.UseAuth)
            {
                options.AddDocumentTransformer((document, _, _) =>
                {
                    document.Components ??= new OpenApiComponents();
                    document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
                    {
                        ["Bearer"] = new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT",
                            Description = "Session JWT from POST /auth/login."
                        },
                        [ApiKeyAuthenticationDefaults.SchemeName] = new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.ApiKey,
                            In = ParameterLocation.Header,
                            Name = ApiKeyAuthenticationDefaults.HeaderName,
                            Description = "API key from POST /auth/apikeys."
                        }
                    };
                    return Task.CompletedTask;
                });

                options.AddOperationTransformer((operation, context, _) =>
                {
                    IList<object> metadata = context.Description.ActionDescriptor.EndpointMetadata;
                    bool requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
                    if (requiresAuth)
                    {
                        operation.Security =
                        [
                            new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [] },
                            new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(ApiKeyAuthenticationDefaults.SchemeName, context.Document)] = [] }
                        ];
                    }
                    return Task.CompletedTask;
                });
            }
        });

        App = Builder.Build();

        App.UseCors(x => x
            .AllowAnyMethod()
            .AllowAnyHeader()
            .SetIsOriginAllowed(_ => true) // allow any origin
            .AllowCredentials()); // allow credentials

        if (EnvVars.UseAuth)
        {
            App.UseAuthentication();
            App.UseAuthorization();
        }

        App.MapDefaultEndpoints();

        RouteGroupBuilder endpoints = new TEndpointsBuilder().AddEndpoints(App, endpointsPrefix);

        endpoints.MapGet("/gitinfo", () => TypedResults.Ok(CurrentGitInfo()))
            .WithName("GetGitInfo")
            .WithTags("GitInfo")
            .WithSummary("Build commit/version/branch info for this service");

        if (EnvVars.UseAuth)
            endpoints.RequireAuthorization();

        App.UseHttpsRedirection();
        
        App.MapOpenApi();
        App.MapScalarApiReference();
    }
    
    /// <summary>Starts the web application and runs until <paramref name="ct"/> is cancelled.</summary>
    /// <param name="ct">Token to stop the application; runs indefinitely if omitted.</param>
    public async Task Run(CancellationToken? ct = null)
    {
        GitInfoResponse gitInfo = CurrentGitInfo();
        App.Logger.LogInformation(
            "Starting {this} (commit {Commit} on {Branch}, version {Version}{Dirty})",
            this, gitInfo.Commit, gitInfo.Branch, gitInfo.Version, gitInfo.IsDirty ? "-dirty" : "");
        await App.RunAsync(ct ?? CancellationToken.None);
    }

    /// <summary>Builds this service's <see cref="GitInfoResponse"/> from the <c>ThisAssembly.Git</c> constants generated by devlooped/GitInfo at build time.</summary>
    internal static GitInfoResponse CurrentGitInfo() => new(
        ThisAssembly.Git.Sha,
        ThisAssembly.Git.Commit,
        ThisAssembly.Git.Branch,
        $"{ThisAssembly.Git.SemVer.Major}.{ThisAssembly.Git.SemVer.Minor}.{ThisAssembly.Git.SemVer.Patch}{ThisAssembly.Git.SemVer.DashLabel}",
        ThisAssembly.Git.CommitDate,
        ThisAssembly.Git.IsDirty);

    /// <summary>Stops and disposes the underlying web application.</summary>
    public async ValueTask DisposeAsync()
    {
        await App.StopAsync();
        await App.DisposeAsync();
    }
}