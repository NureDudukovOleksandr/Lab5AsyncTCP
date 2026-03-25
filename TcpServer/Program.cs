using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TcpServerLaba5
{
    public enum CircuitState { Closed, Open, HalfOpen }

    class Program
    {
        private static CircuitState _state = CircuitState.Closed;
        private static int failureCount = 0;
        private const int MaxFailures = 3;
        private const int RecoveryTimeMs = 10000; 
        private static readonly object lockObj = new object();

        static async Task Main(string[] args)
        {
            TcpListener server = new TcpListener(IPAddress.Any, 8000);
            server.Start();
            Console.WriteLine("[SERVER] Асинхронний сервер запущено на порту 8000");

            while (true)
            {
                
                if (_state == CircuitState.Open)
                {
                    Console.WriteLine("[CB] Стан OPEN. Нові підключення заблоковані...");
                    await Task.Delay(RecoveryTimeMs);
                    lock (lockObj)
                    {
                        _state = CircuitState.HalfOpen;
                        Console.WriteLine("[CB] Стан -> HALF-OPEN. Пробний режим...");
                    }
                }

                try
                {
                    TcpClient client = await server.AcceptTcpClientAsync();
                    _ = HandleClientAsync(client);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERROR] Спроба підключення невдала: {ex.Message}");
                }
            }
        }

        private static async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                try
                {
                    byte[] buffer = new byte[1024];
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5)); // Таймаут 5с

                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                    if (bytesRead > 0)
                    {
                        string msg = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        Console.WriteLine($"[LOG] Отримано: {msg.Trim()}");
                        OnSuccess();
                    }
                }
                catch (OperationCanceledException)
                {
                    Console.WriteLine("[TIMEOUT] Клієнт мовчав більше 5 секунд.");
                    OnFailure();
                }
                catch
                {
                    OnFailure();
                }
            }
        }

        private static void OnSuccess()
        {
            lock (lockObj)
            {
                if (_state == CircuitState.HalfOpen)
                    Console.WriteLine("[CB] Успіх у Half-Open! Стан -> CLOSED.");
                
                _state = CircuitState.Closed;
                failureCount = 0;
            }
        }

        private static void OnFailure()
        {
            lock (lockObj)
            {
                failureCount++;
            
                if (_state == CircuitState.HalfOpen || failureCount >= MaxFailures)
                {
                    _state = CircuitState.Open;
                    failureCount = 0;
                    Console.WriteLine("[CB] КРИТИЧНО! Стан -> OPEN.");
                }
                else
                {
                    Console.WriteLine($"[CB] Помилка ({failureCount}/{MaxFailures})");
                }
            }
        }
    }
}