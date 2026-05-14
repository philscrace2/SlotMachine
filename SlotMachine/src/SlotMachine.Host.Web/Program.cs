using SlotMachine.Host.Web.VmRest;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService();

builder.Services.Configure<VmRestOptions>(
    builder.Configuration.GetSection("VmRest"));

builder.Services.AddSingleton<VmRestStatus>();
builder.Services.AddHostedService<VmRestSupervisor>();

var app = builder.Build();

app.MapGet("/", (VmRestStatus status) =>
{
    return Results.Content($"""
    <html>
      <head>
        <title>SlotMachine Lab Host</title>
      </head>
      <body>
        <h1>SlotMachine Lab Host</h1>

        <h2>vmrest</h2>
        <p><strong>Running:</strong> {status.IsRunning}</p>
        <p><strong>Process Id:</strong> {status.ProcessId}</p>
        <p><strong>Started At:</strong> {status.StartedAt}</p>
        <p><strong>Last Restart At:</strong> {status.LastRestartAt}</p>
        <p><strong>Last Error:</strong> {status.LastError}</p>
      </body>
    </html>
    """, "text/html");
});

app.MapGet("/api/status", (VmRestStatus status) => status);

app.Run();