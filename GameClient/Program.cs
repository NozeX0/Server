using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;

namespace GameClientConsole
{
    class Program
    {
        static void Main(string[] args)
        {
            while (true)
            {
                var games = GetGames();

                Console.Clear();
                Console.WriteLine("=== GAMES ===\n");

                foreach (var g in games)
                {
                    Console.WriteLine($"{g.Id}. {g.Name} - {g.Price}$");
                }

                Console.WriteLine("\nПодгрузить снова? (y/n)");
                string ans = Console.ReadLine();

                if (ans.ToLower() != "y")
                    break;
            }
        }

        static List<Game> GetGames()
        {
            TcpClient client = new TcpClient("127.0.0.1", 5000);
            NetworkStream stream = client.GetStream();

            byte[] data = Encoding.UTF8.GetBytes("get_games");
            stream.Write(data, 0, data.Length);

            StringBuilder sb = new StringBuilder();
            byte[] buffer = new byte[1024];
            int bytes;

            do
            {
                bytes = stream.Read(buffer, 0, buffer.Length);
                sb.Append(Encoding.UTF8.GetString(buffer, 0, bytes));
            }
            while (stream.DataAvailable);

            string json = sb.ToString().Trim();

            Console.WriteLine("JSON FROM SERVER:\n" + json);

            client.Close();

            return JsonConvert.DeserializeObject<List<Game>>(json);
        }
    }

    public class Game
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
    }
}