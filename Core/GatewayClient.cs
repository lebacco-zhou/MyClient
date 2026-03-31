using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace MyClient.Core;

/// <summary>
/// OpenClaw Gateway WebSocket 客户端
/// </summary>
public class GatewayClient : IDisposable
{
    private ClientWebSocket _webSocket;
    private CancellationTokenSource _cts;
    private bool _isConnected;

    public event Action<string> OnMessageReceived;
    public event Action<bool> OnConnectionStatusChanged;

    public bool IsConnected => _isConnected;

    /// <summary>
    /// 连接到 OpenClaw Gateway
    /// </summary>
    /// <param name="gatewayUrl">网关地址，例如: ws://localhost:18789/ws</param>
    /// <param name="token">认证 Token</param>
    public async Task ConnectAsync(string gatewayUrl, string token)
    {
        if (_isConnected)
            throw new InvalidOperationException("Already connected");

        _webSocket = new ClientWebSocket();
        _cts = new CancellationTokenSource();
        
        // 添加认证头
        _webSocket.Options.SetRequestHeader("Authorization", $"token {token}");

        try
        {
            await _webSocket.ConnectAsync(new Uri(gatewayUrl), _cts.Token);
            _isConnected = true;
            OnConnectionStatusChanged?.Invoke(true);
            
            // 启动接收循环
            _ = ReceiveLoopAsync();
        }
        catch (Exception ex)
        {
            throw new ConnectionException($"Failed to connect to Gateway: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 断开连接
    /// </summary>
    public async Task DisconnectAsync()
    {
        if (!_isConnected)
            return;

        _cts.Cancel();
        await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Disconnecting", CancellationToken.None);
        _isConnected = false;
        OnConnectionStatusChanged?.Invoke(false);
    }

    /// <summary>
    /// 发送消息
    /// </summary>
    public async Task SendAsync(string message)
    {
        if (!_isConnected)
            throw new InvalidOperationException("Not connected");

        var bytes = System.Text.Encoding.UTF8.GetBytes(message);
        await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private async Task ReceiveLoopAsync()
    {
        var buffer = new byte[4096];
        
        while (_isConnected && !_cts.Token.IsCancellationRequested)
        {
            try
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = System.Text.Encoding.UTF8.GetString(buffer, 0, result.Count);
                    OnMessageReceived?.Invoke(message);
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    await DisconnectAsync();
                }
            }
            catch (OperationCancelledException)
            {
                // 正常关闭
            }
            catch (Exception ex)
            {
                OnMessageReceived?.Invoke($"Error: {ex.Message}");
                await DisconnectAsync();
            }
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _webSocket?.Dispose();
    }

    public class ConnectionException : Exception
    {
        public ConnectionException(string message, Exception inner) : base(message, inner) { }
    }
}