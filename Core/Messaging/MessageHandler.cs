using System;
using System.Text.Json;

namespace MyClient.Core.Messaging;

/// <summary>
/// OpenClaw 消息协议处理
/// </summary>
public class MessageHandler
{
    public const string ConnectMessageType = "connect";
    public const string HelloOkMessageType = "hello-ok";

    /// <summary>
    /// 创建连接消息
    /// </summary>
    public static string CreateConnectMessage(string token)
    {
        var message = new
        {
            type = ConnectMessageType,
            token = token
        };

        return JsonSerializer.Serialize(message, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    }

    /// <summary>
    /// 创建聊天消息
    /// </summary>
    public static string CreateChatMessage(string text)
    {
        var message = new
        {
            type = "chat",
            text = text
        };

        return JsonSerializer.Serialize(message, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    }

    /// <summary>
    /// 解析响应消息
    /// </summary>
    public static GatewayResponse ParseResponse(string jsonResponse)
    {
        try
        {
            return JsonSerializer.Deserialize<GatewayResponse>(jsonResponse, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
                ?? throw new InvalidOperationException("Invalid response format");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Failed to parse response: {ex.Message}", ex);
        }
    }

    public class GatewayResponse
    {
        public string Type { get; set; }
        public string Status { get; set; }
        public GatewayHelloPayload Hello { get; set; }
        public GatewayErrorPayload Error { get; set; }
    }

    public class GatewayHelloPayload
    {
        public string Presence { get; set; }
        public string Health { get; set; }
        public int StateVersion { get; set; }
        public long UptimeMs { get; set; }
    }

    public class GatewayErrorPayload
    {
        public string Code { get; set; }
        public string Message { get; set; }
    }
}