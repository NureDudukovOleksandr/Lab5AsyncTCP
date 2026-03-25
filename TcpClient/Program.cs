using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace TcpClientLaba5
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== ТЕСТОВИЙ КЛІЄНТ (ЛАБА 5) ===");
            Console.WriteLine("1 - Надіслати дані (Успіх)");
            Console.WriteLine("2 - Підключитися і мовчати (Таймаут)");
            Console.WriteLine("0 - Вихід");

            while (true)
            {
                Console.Write("\nВаш вибір: ");
                string choice = Console.ReadLine();
                if (choice == "0") break;

                try
                {
                    using TcpClient client = new TcpClient();
                    await client.ConnectAsync("127.0.0.1", 8000);
                    using NetworkStream stream = client.GetStream();

                    if (choice == "1")
                    {
                        byte[] data = Encoding.UTF8.GetBytes("Привіт, сервер!");
                        await stream.WriteAsync(data, 0, data.Length);
                        Console.WriteLine("[OK] Дані надіслано.");
                    }
                    else if (choice == "2")
                    {
                        Console.WriteLine("[WAIT] Мовчимо 6 секунд...");
                        await Task.Delay(6000);
                    }
                }
                catch
                {
                    Console.WriteLine("[FAIL] Сервер відхилив запит (можливо, він у стані OPEN)");
                }
            }
        }
    }
}