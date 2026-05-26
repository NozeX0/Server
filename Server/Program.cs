using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Server
{
    class User
    {
        public string Nickname { get; set; } = "";
        public string Color { get; set; } = "";
        public string Email { get; set; } = "";
        public string Ip { get; set; } = "";
        public int Port { get; set; }
        public bool Online { get; set; }
    }

    class PrivateMessage
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime Time { get; set; }
        public bool Delivered { get; set; }
    }

    class GlobalMessage
    {
        public string From { get; set; } = "";
        public string Color { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime Time { get; set; }
    }

    class Program
    {
        static UdpClient server =
            new UdpClient(5000);

        static List<User> users =
            new List<User>();

        static List<PrivateMessage>
            privateMessages =
            new List<PrivateMessage>();

        static List<GlobalMessage>
            globalMessages =
            new List<GlobalMessage>();

        static Dictionary<string, string>
            verificationCodes =
            new Dictionary<string, string>();

        static string usersFile =
            "users.json";

        static string privateFile =
            "private.json";

        static string globalFile =
            "global.json";

        static string GenerateCode()
        {
            Random random =
                new Random();

            return random
                .Next(100000, 999999)
                .ToString();
        }

        static void Main()
        {
            LoadData();

            Console.WriteLine(
                "Server started on port 5000");

            while (true)
            {
                try
                {
                    IPEndPoint client =
                        new IPEndPoint(
                            IPAddress.Any,
                            0);

                    byte[] data =
                        server.Receive(ref client);

                    string text =
                        Encoding.UTF8
                        .GetString(data);

                    Thread thread =
                        new Thread(() =>
                        Handle(text, client));

                    thread.Start();
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        ex.Message);
                }
            }
        }

        static void Handle(
            string text,
            IPEndPoint client)
        {
            try
            {
                string[] parts =
                    text.Split('|');

                if (parts[0] == "REGISTER")
                {
                    string nickname =
                        parts[1];

                    string color =
                        parts[2];

                    string email =
                        parts[3];

                    User? existing =
                        users.FirstOrDefault(
                            x => x.Nickname ==
                            nickname);

                    if (existing != null)
                    {
                        Send(client,
                            "REGISTER_FAILED");

                        return;
                    }

                    string code =
                        GenerateCode();

                    verificationCodes[email] =
                        nickname +
                        "|" +
                        color +
                        "|" +
                        code;

                    EmailService.SendCode(
                        email,
                        code);

                    Send(client,
                        "CODE_SENT");
                }

                else if (parts[0] == "VERIFY")
                {
                    string email =
                        parts[1];

                    string userCode =
                        parts[2];

                    if (
                        !verificationCodes
                        .ContainsKey(email)
                    )
                    {
                        Send(client,
                            "WRONG_CODE");

                        return;
                    }

                    string[] data =
                        verificationCodes[email]
                        .Split('|');

                    string nickname =
                        data[0];

                    string color =
                        data[1];

                    string realCode =
                        data[2];

                    if (realCode != userCode)
                    {
                        Send(client,
                            "WRONG_CODE");

                        return;
                    }

                    users.Add(new User
                    {
                        Nickname = nickname,
                        Color = color,
                        Email = email,
                        Ip = client.Address
                        .ToString(),
                        Port = client.Port,
                        Online = true
                    });

                    verificationCodes
                        .Remove(email);

                    SaveData();

                    Send(client,
                        "REGISTER_SUCCESS");
                }

                else if (parts[0] == "LOGIN")
                {
                    string nickname =
                        parts[1];

                    User? user =
                        users.FirstOrDefault(
                            x => x.Nickname ==
                            nickname);

                    if (user == null)
                    {
                        Send(client,
                            "LOGIN_FAILED");

                        return;
                    }

                    user.Ip =
                        client.Address.ToString();

                    user.Port =
                        client.Port;

                    user.Online = true;

                    SaveData();

                    Send(client,
                        "LOGIN_SUCCESS|" +
                        user.Color);

                    var unread =
                        privateMessages
                        .Where(x =>
                            x.To == nickname
                            &&
                            !x.Delivered)
                        .ToList();

                    foreach (var msg in unread)
                    {
                        Send(client,
                            "PRIVATE|" +
                            msg.From +
                            "|" +
                            msg.Message);

                        msg.Delivered = true;
                    }

                    SaveData();

                    foreach (
                        var msg in
                        globalMessages.TakeLast(20))
                    {
                        Send(client,
                            "GLOBAL|" +
                            msg.From +
                            "|" +
                            msg.Color +
                            "|" +
                            msg.Message);
                    }
                }

                else if (parts[0] == "GLOBAL")
                {
                    string from =
                        parts[1];

                    string message =
                        parts[2];

                    User user =
                        users.First(
                            x => x.Nickname ==
                            from);

                    globalMessages.Add(
                        new GlobalMessage
                        {
                            From = from,
                            Color = user.Color,
                            Message = message,
                            Time = DateTime.Now
                        });

                    SaveData();

                    foreach (
                        var u in users
                        .Where(x => x.Online))
                    {
                        IPEndPoint end =
                            new IPEndPoint(
                                IPAddress.Parse(
                                    u.Ip),
                                u.Port);

                        Send(end,
                            "GLOBAL|" +
                            from +
                            "|" +
                            user.Color +
                            "|" +
                            message);
                    }
                }

                else if (parts[0] == "PRIVATE")
                {
                    string from =
                        parts[1];

                    string to =
                        parts[2];

                    string message =
                        parts[3];

                    PrivateMessage pm =
                        new PrivateMessage
                        {
                            From = from,
                            To = to,
                            Message = message,
                            Time = DateTime.Now,
                            Delivered = false
                        };

                    privateMessages.Add(pm);

                    SaveData();

                    User? receiver =
                        users.FirstOrDefault(
                            x => x.Nickname == to);

                    if (
                        receiver != null
                        &&
                        receiver.Online
                    )
                    {
                        IPEndPoint end =
                            new IPEndPoint(
                                IPAddress.Parse(
                                    receiver.Ip),
                                receiver.Port);

                        Send(end,
                            "PRIVATE|" +
                            from +
                            "|" +
                            message);

                        pm.Delivered = true;

                        SaveData();
                    }
                }

                else if (parts[0] == "GET_PRIVATE")
                {
                    string user1 =
                        parts[1];

                    string user2 =
                        parts[2];

                    var history =
                        privateMessages
                        .Where(x =>
                        (
                            x.From == user1
                            &&
                            x.To == user2
                        )
                        ||
                        (
                            x.From == user2
                            &&
                            x.To == user1
                        ));

                    foreach (
                        var msg in
                        history.TakeLast(30))
                    {
                        Send(client,
                            "PRIVATE_HISTORY|" +
                            msg.From +
                            "|" +
                            msg.Message);
                    }
                }

                else if (parts[0] == "EXIT")
                {
                    string nickname =
                        parts[1];

                    User? user =
                        users.FirstOrDefault(
                            x => x.Nickname ==
                            nickname);

                    if (user != null)
                    {
                        user.Online = false;

                        SaveData();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    ex.Message);
            }
        }

        static void Send(
            IPEndPoint endPoint,
            string text)
        {
            try
            {
                byte[] data =
                    Encoding.UTF8
                    .GetBytes(text);

                server.Send(
                    data,
                    data.Length,
                    endPoint);
            }
            catch
            {

            }
        }

        static void LoadData()
        {
            if (File.Exists(usersFile))
            {
                users =
                    JsonSerializer
                    .Deserialize<List<User>>
                    (
                        File.ReadAllText(
                            usersFile)
                    )
                    ??
                    new List<User>();
            }

            if (File.Exists(privateFile))
            {
                privateMessages =
                    JsonSerializer
                    .Deserialize
                    <
                        List<PrivateMessage>
                    >
                    (
                        File.ReadAllText(
                            privateFile)
                    )
                    ??
                    new List<PrivateMessage>();
            }

            if (File.Exists(globalFile))
            {
                globalMessages =
                    JsonSerializer
                    .Deserialize
                    <
                        List<GlobalMessage>
                    >
                    (
                        File.ReadAllText(
                            globalFile)
                    )
                    ??
                    new List<GlobalMessage>();
            }
        }

        static void SaveData()
        {
            File.WriteAllText(
                usersFile,
                JsonSerializer.Serialize(
                    users));

            File.WriteAllText(
                privateFile,
                JsonSerializer.Serialize(
                    privateMessages));

            File.WriteAllText(
                globalFile,
                JsonSerializer.Serialize(
                    globalMessages));
        }
    }
}