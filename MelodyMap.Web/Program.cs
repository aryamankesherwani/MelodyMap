using System.Threading.RateLimiting;
using MelodyMap.Web.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

const string songRateLimitPolicy = "SongPerIp";

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddPageApplicationModelConvention(
        "/Song",
        model => model.EndpointMetadata.Add(new EnableRateLimitingAttribute(songRateLimitPolicy)));
});

builder.Services.AddMemoryCache(options =>
{
    // Cap cached playlist results and song previews so memory stays bounded.
    options.SizeLimit = 500;
});

builder.Services.AddSingleton(_ => new OutgoingRateLimiter(maxRequests: 15, window: TimeSpan.FromMinutes(1)));
builder.Services.AddHttpClient(PreviewService.HttpClientName, client =>
{
    client.Timeout = PreviewService.RequestTimeout;
    client.MaxResponseContentBufferSize = PreviewService.MaxResponseBytes;
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false
});
builder.Services.AddScoped<PreviewService>();

// Behind a hosting proxy, RemoteIpAddress is the proxy's address.
// Outside Development, forwarded headers are configured below so the real visitor IP is used.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/html; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            """
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8" /><title>Too many requests - MelodyMap</title></head>
            <body>
                <h1>Too many requests</h1>
                <p>You have requested too many song previews in a short time. Please wait a minute and try again.</p>
                <p><a href="/">Back to input page</a></p>
            </body>
            </html>
            """,
            cancellationToken);
    };

    options.AddPolicy(songRateLimitPolicy, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                // Keep each visitor below the app-wide outgoing limit so one IP cannot exhaust it.
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

if (!builder.Environment.IsDevelopment())
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        // The real visitor IP is needed for the /Song per-IP rate limit (and X-Forwarded-Proto for HTTPS redirection).
        // Trusting these headers is only safe because the app is reachable only through the host's front end.
        // Uses KnownIPNetworks (the .NET 10 replacement for obsolete KnownNetworks, ASPDEPR005).
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

// Load the hand-checked dataset once at startup so every request reuses it.
builder.Services.AddSingleton(sp =>
    DatasetStore.LoadFromAppDirectory(
        AppContext.BaseDirectory,
        sp.GetRequiredService<ILogger<DatasetStore>>()));

var app = builder.Build();

// Trigger dataset load at startup so any missing-file or parse warnings are logged immediately.
_ = app.Services.GetRequiredService<DatasetStore>();

var isDevelopment = app.Environment.IsDevelopment();

// Must run as the very first middleware, before the security-headers middleware.
if (!isDevelopment)
{
    app.UseForwardedHeaders();
}

// Register at the start of the pipeline so normal, error, 404, and 429 responses all get these headers.
var contentSecurityPolicy = ContentSecurityPolicy.Build();
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;

        // Stops browsers from guessing a different content type (MIME sniffing).
        headers["X-Content-Type-Options"] = "nosniff";
        // Prevents leaking the current page URL (which can include a playlist ID) to other sites.
        headers["Referrer-Policy"] = "no-referrer";
        // Blocks embedding the site in frames or iframes to prevent clickjacking.
        headers["X-Frame-Options"] = "DENY";
        // Disables browser features this app does not use (camera, microphone, location).
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

        if (!isDevelopment)
        {
            // Restricts allowed sources for images, audio, styles, scripts, objects, forms, and frames.
            headers["Content-Security-Policy"] = contentSecurityPolicy;
        }

        return Task.CompletedTask;
    });

    await next(context);
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/NotFound", "?code={0}");

app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthorization();

app.MapGet("/healthz", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Text("ok", "text/plain");
});

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
