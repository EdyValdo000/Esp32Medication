using System.Net.Sockets;
using System.Text;

namespace Esp32Medication.Connections;

public class WifiConnection
{
    private TcpClient? _client;
    private StreamWriter? _writer;
    private StreamReader? _reader;
    private CancellationTokenSource? _cts;
    private DateTime _lastPingReceived = DateTime.Now;
    private readonly TimeSpan _pingTimeout = TimeSpan.FromSeconds(45); // 45 segundos sem ping

    public bool IsConnected => _client != null && _client.Connected;
    public event EventHandler<string>? DataReceived;
    public event EventHandler? Disconnected;
    public event EventHandler? PingReceived;

    public async Task<bool> ConnectAsync(string ip, int port = 23)
    {
        try
        {
            _client = new TcpClient();
            var connectTask = _client.ConnectAsync(ip, port);
            if (await Task.WhenAny(connectTask, Task.Delay(5000)) != connectTask)
            {
                return false;
            }

            var stream = _client.GetStream();
            _writer = new StreamWriter(stream) { AutoFlush = true };
            _reader = new StreamReader(stream);

            _cts = new CancellationTokenSource();
            _lastPingReceived = DateTime.Now;
            _ = Task.Run(ReceiveLoopAsync);
            _ = Task.Run(PingMonitorAsync);

            return true;
        }
        catch
        {
            Disconnect();
            return false;
        }
    }

    public void Disconnect()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;

        _writer?.Close();
        _reader?.Close();
        _client?.Close();

        _writer = null;
        _reader = null;
        _client = null;

        Disconnected?.Invoke(this, EventArgs.Empty);
    }

    public async Task<bool> SendAsync(string command)
    {
        if (!IsConnected || _writer == null) return false;

        try
        {
            if (!command.EndsWith("*")) command += "*";
            await _writer.WriteLineAsync(command);
            return true;
        }
        catch
        {
            Disconnect();
            return false;
        }
    }

    public async Task<string?> SendAndReceiveAsync(string command, int timeoutMs = 5000)
    {
        if (!IsConnected) return null;

        var tcs = new TaskCompletionSource<string?>();

        void handler(object? s, string data)
        {
            // Ignorar pings para não interferir com a resposta esperada
            if (data == "PING") return;
            tcs.TrySetResult(data);
        }

        try
        {
            DataReceived += handler;

            if (!await SendAsync(command))
                return null;

            var task = await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs));
            return task == tcs.Task ? await tcs.Task : null;
        }
        finally
        {
            DataReceived -= handler;
        }
    }

    public async Task<string?> ReceiveSpecificAsync(string expectedStart, int timeoutMs = 3000)
    {
        var tcs = new TaskCompletionSource<string?>();

        void handler(object? s, string data)
        {
            if (data == "PING") return;
            if (data.StartsWith(expectedStart))
            {
                tcs.TrySetResult(data);
            }
        }

        try
        {
            DataReceived += handler;
            var task = await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs));
            return task == tcs.Task ? await tcs.Task : null;
        }
        finally
        {
            DataReceived -= handler;
        }
    }

    private async Task ReceiveLoopAsync()
    {
        try
        {
            while (IsConnected && _reader != null && !_cts!.Token.IsCancellationRequested)
            {
                try
                {
                    string? line = await _reader.ReadLineAsync();
                    if (line != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"RECEBIDO: {line}");

                        // Responder ao ping automaticamente
                        if (line == "PING")
                        {
                            await SendAsync("PONG");
                            _lastPingReceived = DateTime.Now;
                            PingReceived?.Invoke(this, EventArgs.Empty);
                            continue;
                        }

                        // Atualizar timestamp para qualquer atividade
                        _lastPingReceived = DateTime.Now;
                        DataReceived?.Invoke(this, line);
                    }
                    await Task.Delay(10, _cts.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    break;
                }
            }
        }
        finally
        {
            if (IsConnected)
            {
                Disconnect();
            }
        }
    }

    private async Task PingMonitorAsync()
    {
        try
        {
            while (IsConnected && !_cts!.Token.IsCancellationRequested)
            {
                await Task.Delay(5000, _cts.Token); // Verificar a cada 5 segundos

                if (DateTime.Now - _lastPingReceived > _pingTimeout)
                {
                    System.Diagnostics.Debug.WriteLine("Timeout: Sem resposta do ESP32");
                    Disconnect();
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Ignorar
        }
    }
}