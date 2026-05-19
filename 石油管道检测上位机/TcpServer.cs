using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace 腐蚀检测上位机
{
    public class TcpServer
    {
        private Socket _listenSocket;
        private readonly Dictionary<Socket, Task> _clientSockets = new Dictionary<Socket, Task>();
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        // 回调
        public Action<Socket, int> OnClientConnected;
        public Action<String, int> OnClientDisconnected;
        public Action<Socket, byte[],int> OnDataReceived;



        public IReadOnlyDictionary<Socket, Task> Clients => _clientSockets;

        /// <summary>
        /// 启动服务器（IP+端口）
        /// </summary>
        public async Task StartServer(string listenIP, int port)
        {
            try
            {
                _listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint listenPoint = new IPEndPoint(IPAddress.Parse(listenIP), port);

                _listenSocket.Bind(listenPoint);
                _listenSocket.Listen(100);
                Console.WriteLine($"[服务器] 已启动 → {listenIP}:{port}");

                while (!_cts.Token.IsCancellationRequested)
                {
                    var clientSocket = await _listenSocket.AcceptAsync();
                    _=ProcessClientAsync(clientSocket);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"服务器异常：{ex.Message}");
            }
            finally
            {
                StopServer();
            }
        }

        /// <summary>
        /// 新连接通知主程序
        /// </summary>
        private async Task ProcessClientAsync(Socket clientSocket)
        {
            try
            {
                // 先加入字典！！！
                lock (_clientSockets)
                    _clientSockets.Add(clientSocket, ReceiveLoopAsync(clientSocket, _cts.Token));

                // ====================== 关键：加入后 直接取 Count 传给主程序 ======================
                int count;
                lock (_clientSockets)
                    count = _clientSockets.Count;
                Console.WriteLine("count "+ count.ToString());

                OnClientConnected?.Invoke(clientSocket, count);

                await _clientSockets[clientSocket];

            }
            catch
            {
                SafeRemoveClient(clientSocket);
            }
        }

        private async Task ReceiveLoopAsync(Socket clientSocket, CancellationToken token)
        {
            byte[] buffer = new byte[1024*4];
            try
            {
                while (!token.IsCancellationRequested)
                {
                    int len = await clientSocket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None);
                    if (len == 0) break;

                    //string msg = Encoding.UTF8.GetString(buffer, 0, len);
                    OnDataReceived?.Invoke(clientSocket, buffer,len);
                }
            }
            catch { }
            finally
            {
                SafeRemoveClient(clientSocket);
            }
        }

        #region 发送
        public async Task SendToClient(Socket clientSocket, string message)
        {
            if (clientSocket == null || !clientSocket.Connected) return;
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(message);
                await clientSocket.SendAsync(new ArraySegment<byte>(data), SocketFlags.None);
            }
            catch { SafeRemoveClient(clientSocket); }
        }

        public async Task Broadcast(string message)
        {
            List<Socket> clients;
            lock (_clientSockets) clients = new List<Socket>(_clientSockets.Keys);
            foreach (var c in clients) await SendToClient(c, message);
        }
        #endregion

        #region 安全关闭
        private void SafeRemoveClient(Socket clientSocket)
        {
            //Console.WriteLine($"\n【客户端断开】{clientSocket.RemoteEndPoint}");
            String ip = clientSocket.RemoteEndPoint.ToString();
            bool removed = false;
            lock (_clientSockets)
            {
                removed = _clientSockets.Remove(clientSocket);
            }

            if (removed)
            {
                try
                {
                    if (clientSocket.Connected)
                        clientSocket.Shutdown(SocketShutdown.Both);
                    clientSocket.Close(100);
                }
                catch { }

                // 断开也直接传真实数量
                int count;
                lock (_clientSockets)
                    count = _clientSockets.Count;

                OnClientDisconnected?.Invoke(ip, count);
            }
        }

        public void StopServer()
        {
            try
            {
                _cts.Cancel();
                List<Socket> clients;
                lock (_clientSockets) clients = new List<Socket>(_clientSockets.Keys);

                foreach (var c in clients)
                {
                    try
                    {
                        if (c.Connected) c.Shutdown(SocketShutdown.Both);
                        c.Close(100);
                    }
                    catch { }
                }

                lock (_clientSockets) _clientSockets.Clear();
                _listenSocket?.Close();
            }
            catch { }
        }
        #endregion
    }

}
