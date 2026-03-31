using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace MyClient.Core;

/// <summary>
/// 安全creds管理器 - 使用 DPAPI 加密存储凭据
/// </summary>
public class SecureCredentialsManager
{
    private const string RegistryPath = @"Software\MyClient";
    private const string GatewayUrlKey = "GatewayUrl";
    private const string EncryptedTokenKey = "EncryptedToken";

    /// <summary>
    /// 保存凭据（使用 DPAPI 加密）
    /// </summary>
    public static void SaveCredentials(string gatewayUrl, string token)
    {
        try
        {
            // 加密 Token
            byte[] encryptedToken = ProtectedData.Protect(
                System.Text.Encoding.UTF8.GetBytes(token),
                null,
                DataProtectionScope.CurrentUser
            );

            // 保存到注册表
            using (var key = Registry.CurrentUser.CreateSubKey(RegistryPath))
            {
                key.SetValue(GatewayUrlKey, gatewayUrl);
                key.SetValue(EncryptedTokenKey, encryptedToken, RegistryValueKind.Binary);
            }
        }
        catch (Exception ex)
        {
            throw new SecurityException($"Failed to save credentials: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 读取凭据（自动解密）
    /// </summary>
    public static (string GatewayUrl, string Token) LoadCredentials()
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RegistryPath))
            {
                if (key == null)
                    throw new InvalidOperationException("No credentials found. Please configure first.");

                var gatewayUrl = key.GetValue(GatewayUrlKey) as string;
                var encryptedToken = key.GetValue(EncryptedTokenKey) as byte[];

                if (string.IsNullOrEmpty(gatewayUrl) || encryptedToken == null)
                    throw new InvalidOperationException("Invalid credentials stored.");

                // 解密 Token
                byte[] decryptedToken = ProtectedData.Unprotect(
                    encryptedToken,
                    null,
                    DataProtectionScope.CurrentUser
                );

                return (gatewayUrl, System.Text.Encoding.UTF8.GetString(decryptedToken));
            }
        }
        catch (Exception ex)
        {
            throw new SecurityException($"Failed to load credentials: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 删除凭据
    /// </summary>
    public static void DeleteCredentials()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKey(RegistryPath, throwOnMissingKey: false);
        }
        catch (Exception ex)
        {
            throw new SecurityException($"Failed to delete credentials: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 检查是否已保存凭据
    /// </summary>
    public static bool HasCredentials()
    {
        using (var key = Registry.CurrentUser.OpenSubKey(RegistryPath))
        {
            return key?.GetValue(GatewayUrlKey) != null;
        }
    }
}