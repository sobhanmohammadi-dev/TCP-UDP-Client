using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.IO;

namespace Client
{
    class Program
    {
        static TcpClient tcpClient;
        static UdpClient udpClient;
        static string username;
        static IPEndPoint serverUdpEndPoint = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 9999);
        static bool running = true;
        
        static void Main()
        {
            Console.Write("Enter username: ");
            username = Console.ReadLine();

            try
            {
                tcpClient = new TcpClient();
                tcpClient.Connect("127.0.0.1", 8888);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to connect: {ex.Message}");
                return;
            }
    
            udpClient = new UdpClient(0); 
            int udpPort = ((IPEndPoint)udpClient.Client.LocalEndPoint).Port;

            StreamWriter tcpWriter = new StreamWriter(tcpClient.GetStream()) { AutoFlush = true };
            tcpWriter.WriteLine($"LOGIN:{username}:{udpPort}");

            Thread udpReceiveThread = new Thread(ReceiveUdpMessages);
            udpReceiveThread.Start();

            Thread tcpMonitorThread = new Thread(MonitorTcp);
            tcpMonitorThread.Start();

            Console.WriteLine("Connected! Type messages. /quit to exit.");

            while (running)
            {
                string input = Console.ReadLine();
                if (input == "/quit")
                {
                    try
                    {
                        tcpWriter.WriteLine("/quit");
                    }
                    catch { }
                    running = false;
                    break;
                }

                if (string.IsNullOrEmpty(input))
                {
                    Console.WriteLine("pls write something");
                }
                else
                {
                    try
                    {
                        string message = $"{username}:{input}";
                        byte[] data = Encoding.UTF8.GetBytes(message);
                        udpClient.Send(data, data.Length, serverUdpEndPoint);
                        Console.WriteLine("Your msg go");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Failed to send message: {ex.Message}");
                        running = false;
                        break;
                    }
                }
            }

            Cleanup();
        }

        static void ReceiveUdpMessages()
        {
            IPEndPoint remoteEp = new IPEndPoint(IPAddress.Any, 0);
            while (running)
            {
                try
                {
                    udpClient.Client.ReceiveTimeout = 1000;
                    
                    byte[] data = udpClient.Receive(ref remoteEp);
                    string message = Encoding.UTF8.GetString(data);
                    Console.WriteLine(message);
                }
                catch (SocketException ex) 
                {
                    if (ex.SocketErrorCode == SocketError.TimedOut)
                    {
                        continue;
                    }
                    else if (!running)
                    {
                        break;
                    }
                }
                catch { }
            }
        }

        static void MonitorTcp()
        {
            try
            {
                StreamReader reader = new StreamReader(tcpClient.GetStream());
                while (running)
                {
                    string line = reader.ReadLine();
                    if (line == null) 
                    {
                        Console.WriteLine("\n[Server disconnected the connection]");
                        running = false;
                        break;
                    }
                }
            }
            catch (IOException)
            {
                if (running)
                {
                    Console.WriteLine("\n[Server disconnected abruptly!]");
                    running = false;
                }
            }
            catch (Exception ex)
            {
                if (running)
                {
                    Console.WriteLine($"\n[TCP Monitor error: {ex.Message}]");
                    running = false;
                }
            }
            finally
            {
                if (running == false)
                {
                    Console.WriteLine("Press any key to exit...");
                    Cleanup();
                    Environment.Exit(0);
                }
            }
        }

        static void Cleanup()
        {
            running = false;
            
            try
            {
                udpClient?.Close();
            }
            catch { }
            
            try
            {
                tcpClient?.Close();
            }
            catch { }
        }
    }
}