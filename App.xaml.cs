using Microsoft.UI.Xaml;
using MyClient.Core;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace MyClient;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    private GatewayClient _gatewayClient;

    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        this.InitializeComponent();
        
        // 初始化 Gateway 客户端
        _gatewayClient = new GatewayClient();
        _gatewayClient.OnMessageReceived += OnMessageReceived;
        _gatewayClient.OnConnectionStatusChanged += OnConnectionStatusChanged;
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        m_window = new MainWindow(_gatewayClient);
        m_window.Activate();
    }

    private void OnMessageReceived(string message)
    {
        // 处理收到的消息
        // 可以在这里解析和显示消息
    }

    private void OnConnectionStatusChanged(bool isConnected)
    {
        // 处理连接状态变化
    }

    private Window m_window;
}