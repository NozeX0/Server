using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using Newtonsoft.Json;

namespace GameClientWPF
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadGames();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadGames();
        }

        void LoadGames()
        {
            GamesList.ItemsSource = GetGames();
        }

        List<Game> GetGames()
        {
            TcpClient client = new TcpClient("127.0.0.1", 5000);
            NetworkStream stream = client.GetStream();

            byte[] data = Encoding.UTF8.GetBytes("get_games");
            stream.Write(data, 0, data.Length);

            byte[] buffer = new byte[8192];
            int bytes = stream.Read(buffer, 0, buffer.Length);

            string json = Encoding.UTF8.GetString(buffer, 0, bytes);

            client.Close();

            return JsonConvert.DeserializeObject<List<Game>>(json);
        }
    }

    public class Game
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public int YearOfRelease { get; set; }
    }
}