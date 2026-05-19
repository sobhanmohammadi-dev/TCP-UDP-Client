using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.IO;

namespace Server
{
    public class UserInfo
    {
        public string Username { get; set; }
        public TcpClient TcpClient { get; set; }
        public IPEndPoint UdpEndPoint { get; set; }
    }
}
