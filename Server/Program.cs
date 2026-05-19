using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.IO;

namespace Server
{
    class Program
    {
        static Dictionary<string, UserInfo> users = new Dictionary<string, UserInfo>();
        static readonly object usersLock = new object();
        static TcpListener tcpListener;
        static UdpClient udpServer;
        
        static void Main()
        {
            tcpListener = new TcpListener(IPAddress.Any, 8888);
            tcpListener.Start();
            udpServer = new UdpClient(9999);

            Console.WriteLine("Server started. TCP:8888, UDP:9999");
    
            Thread udpThread = new Thread(ReceiveUdp);
            udpThread.Start();

            while (true)
            {
                TcpClient tcpClient = tcpListener.AcceptTcpClient();
                Thread clientThread = new Thread(() => HandleClient(tcpClient));
                clientThread.Start();
            }
        }
        
        static void ReceiveUdp()
        {
            IPEndPoint remoteEp = new IPEndPoint(IPAddress.Any, 0);
            while (true)
            {
                byte[] data = udpServer.Receive(ref remoteEp);
                Console.WriteLine($"RAW UDP received from {remoteEp}: {Encoding.UTF8.GetString(data)}");
                string message = Encoding.UTF8.GetString(data);
                string[] parts = message.Split(new[] { ':' }, 2);
                if (parts.Length < 2) continue;
                string sender = parts[0];
                string text = parts[1];

                lock (usersLock)
                {
                    foreach (var user in users.Values)
                    {
                        if (user.Username != sender)
                        {
                            byte[] msgBytes = Encoding.UTF8.GetBytes(message);
                            udpServer.Send(msgBytes, msgBytes.Length, user.UdpEndPoint);
                        }
                    }
                }
            }
        }
        
    static void HandleClient(TcpClient tcpClient)
    {
        NetworkStream stream = tcpClient.GetStream();
        StreamReader reader = new StreamReader(stream);
        StreamWriter writer = new StreamWriter(stream) { AutoFlush = true };

        string loginLine = null;
        try
        {
            loginLine = reader.ReadLine();
        }
        catch (IOException ex) when (ex.InnerException is SocketException se && se.SocketErrorCode == SocketError.ConnectionReset)
        {
            Console.WriteLine("Client disconnected before sending login info.");
            tcpClient.Close();
            return;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error reading login: {ex.Message}");
            tcpClient.Close();
            return;
        }

        if (loginLine == null || !loginLine.StartsWith("LOGIN:"))
        {
            tcpClient.Close();
            return;
        }

        string[] parts = loginLine.Split(':');
        if (parts.Length != 3) 
        { 
            tcpClient.Close(); 
            return; 
        }
        
        string username = parts[1];
        int udpPort;
        if (!int.TryParse(parts[2], out udpPort))
        {
            tcpClient.Close();
            return;
        }

        IPEndPoint udpEndPoint = new IPEndPoint(
            ((IPEndPoint)tcpClient.Client.RemoteEndPoint).Address,
            udpPort);

        UserInfo newUser = new UserInfo
        {
            Username = username,
            TcpClient = tcpClient,
            UdpEndPoint = udpEndPoint
        };

        lock (usersLock) 
            users.Add(username, newUser);

        Console.WriteLine($"{username} joined. UDP endpoint: {udpEndPoint}");
        BroadcastSystemMessage($"{username} joined the room.", "");

        string line = null;
        try
        {
            while ((line = reader.ReadLine()) != null)
            {
                if (line == "/quit")
                    break;
            }
        }
        catch (IOException ex) when (ex.InnerException is SocketException se && 
                                      se.SocketErrorCode == SocketError.ConnectionReset)
        {
            Console.WriteLine($"Client {username} disconnected abruptly (connection reset).");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error reading from {username}: {ex.Message}");
        }
        finally
        {
            lock (usersLock)
            {
                if (users.ContainsKey(username))
                {
                    users.Remove(username);
                    Console.WriteLine($"{username} removed from users list.");
                    BroadcastSystemMessage($"{username} left the room (disconnected).", "");
                }
            }
            
            try
            {
                if (tcpClient.Connected)
                    tcpClient.Close();
            }
            catch { }
            
            Console.WriteLine($"{username} disconnected.");
        }
    }
        
        static void BroadcastSystemMessage(string message, string excludeUser)
        {
            byte[] data = Encoding.UTF8.GetBytes($"SYSTEM:{message}");
            lock (usersLock)
            {
                foreach (var user in users.Values)
                {
                    if (user.Username != excludeUser)
                        udpServer.Send(data, data.Length, user.UdpEndPoint);
                }
            }
        }
        
    }
};
