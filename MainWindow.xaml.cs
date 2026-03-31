using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MyClient.Core;
using MyClient.Core.Messaging;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace MyClient;

public sealed partial class MainWindow : Window
{
    private readonly GatewayClient _gatewayClient;
    private const string DefaultGatewayUrl = "ws://localhost:18789/ws";

    public MainWindow(GatewayClient gatewayClient)
    {
        this.InitializeComponent();
        _gatewayClient = gatewayClient;
        
        // 检查是否有保存的凭据
        if (CredentialsManager.HasCredentials())
        {
            try
            {
                var (url, token) = CredentialsManager.LoadCredentials();
                // 使用保存的凭据自动连接
                _ = ConnectWithTokenAsync(url, token);
            }
            catch
            {
                // 凭据无效，显示登录界面
            }
        }
    }

    private async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        var token = TokenTextBox.Text?.Trim();
        if (string.IsNullOrEmpty(token))
        {
            StatusText.Text = "Please enter an OpenClaw Gateway token";
            return;
        }

        await ConnectWithTokenAsync(DefaultGatewayUrl, token);
    }

    private async Task ConnectWithTokenAsync(string gatewayUrl, string token)
    {
        ConnectButton.IsEnabled = false;
        StatusText.Text = "Connecting to OpenClaw Gateway...";

        try
        {
            // 连接到 Gateway
            await _gatewayClient.ConnectAsync(gatewayUrl, token);

            // 发送连接认证消息
            var connectMessage = MessageHandler.CreateConnectMessage(token);
            await _gatewayClient.SendAsync(connectMessage);

            StatusText.Text = "Connected to OpenClaw Gateway!";
            
            // 保存凭据
            CredentialsManager.SaveCredentials(gatewayUrl, token);
        }
        catch (GatewayClient.ConnectionException ex)
        {
            StatusText.Text = $"Connection failed: {ex.Message}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
        }
        finally
        {
            ConnectButton.IsEnabled = true;
        }
    }
}