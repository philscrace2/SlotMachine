using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace SlotMachine.Host.Web.VmRest;

public sealed class VmRestSupervisor : BackgroundService
{
    private readonly VmRestOptions _options;
    private readonly VmRestStatus _status;
    private readonly ILogger<VmRestSupervisor> _logger;
    private Process? _process;

    public VmRestSupervisor(
        IOptions<VmRestOptions> options,
        VmRestStatus status,
        ILogger<VmRestSupervisor> logger)
    {
        _options = options.Value;
        _status = status;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_process is null || _process.HasExited)
                {
                    StartVmRest();
                }

                _status.IsRunning = _process is { HasExited: false };
                _status.ProcessId = _process is { HasExited: false } ? _process.Id : null;
            }
            catch (Exception ex)
            {
                _status.LastError = ex.Message;
                _logger.LogError(ex, "Failed while supervising vmrest.");
            }

            await Task.Delay(
                TimeSpan.FromSeconds(_options.RestartDelaySeconds),
                stoppingToken);
        }
    }

    private void StartVmRest()
    {
        if (!File.Exists(_options.ExecutablePath))
            throw new FileNotFoundException("vmrest.exe was not found.", _options.ExecutablePath);

        _logger.LogInformation("Starting vmrest: {Path} {Arguments}",
            _options.ExecutablePath,
            _options.Arguments);

        _process?.Dispose();

        _process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _options.ExecutablePath,
                Arguments = _options.Arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true
            },
            EnableRaisingEvents = true
        };

        // Capture stdout
        _process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                _logger.LogInformation("vmrest [stdout]: {Output}", e.Data);
            }
        };

        // Capture stderr
        _process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                _logger.LogError("vmrest [stderr]: {Error}", e.Data);
                _status.LastError = e.Data;
            }
        };

        _process.Exited += (_, _) =>
        {
            var exitCode = _process?.ExitCode ?? -1;

            _status.IsRunning = false;
            _status.ProcessId = null;
            _status.LastRestartAt = DateTimeOffset.Now;

            _logger.LogWarning("vmrest exited with code {ExitCode}. It will be restarted by the supervisor.", exitCode);
        };

        try
        {
            _process.Start();

            // Begin async read of output streams
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            _status.IsRunning = true;
            _status.ProcessId = _process.Id;
            _status.StartedAt = DateTimeOffset.Now;
            _status.LastRestartAt = DateTimeOffset.Now;
            _status.LastError = null;

            _logger.LogInformation("vmrest started successfully with PID {ProcessId}", _process.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start vmrest process");
            _status.LastError = ex.Message;
            throw;
        }
    }
}