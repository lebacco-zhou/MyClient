using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MyClient.Core.Security;

/// <summary>
/// 应用层加密服务 - AES-256-GCM
/// </summary>
public class EncryptionService
{
    private const int KeySize = 256;
    private const int IvSize = 12;
    private const int TagSize = 16;

    /// <summary>
    /// 使用密钥加密消息
    /// </summary>
    public static string Encrypt(string plainText, byte[] key)
    {
        if (string.IsNullOrEmpty(plainText))
            throw new ArgumentException("Plain text cannot be empty");

        if (key == null || key.Length != 32)
            throw new ArgumentException("Key must be 256 bits (32 bytes)");

        using (var aes = Aes.Create())
        {
            aes.KeySize = KeySize;
            aes.BlockSize = 128;
            aes.Mode = CipherMode.GCM;
            aes.Padding = PaddingMode.None;

            // 生成随机 IV
            byte[] iv = new byte[IvSize];
            RandomNumberGenerator.Fill(iv);

            // 加密
            using (var encryptor = aes.CreateEncryptor(key, iv))
            {
                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                
                // 获取认证标签
                byte[] tag = new byte[TagSize];
                Array.Copy(encryptedBytes, encryptedBytes.Length - TagSize, tag, 0, TagSize);
                
                // 合并 IV + 密文 + Tag
                byte[] result = new byte[iv.Length + encryptedBytes.Length - TagSize + tag.Length];
                Array.Copy(iv, result, iv.Length);
                Array.Copy(encryptedBytes, result.Length - tag.Length - iv.Length, result, iv.Length, encryptedBytes.Length - TagSize);
                Array.Copy(tag, 0, result, result.Length - tag.Length, tag.Length);

                return Convert.ToBase64String(result);
            }
        }
    }

    /// <summary>
    /// 使用密钥解密消息
    /// </summary>
    public static string Decrypt(string cipherText, byte[] key)
    {
        if (string.IsNullOrEmpty(cipherText))
            throw new ArgumentException("Cipher text cannot be empty");

        if (key == null || key.Length != 32)
            throw new ArgumentException("Key must be 256 bits (32 bytes)");

        byte[] cipherBytes = Convert.FromBase64String(cipherText);

        using (var aes = Aes.Create())
        {
            aes.KeySize = KeySize;
            aes.BlockSize = 128;
            aes.Mode = CipherMode.GCM;
            aes.Padding = PaddingMode.None;

            // 分离 IV、密文和 Tag
            byte[] iv = new byte[IvSize];
            byte[] tag = new byte[TagSize];
            byte[] encryptedData = new byte[cipherBytes.Length - IvSize - TagSize];

            Array.Copy(cipherBytes, 0, iv, 0, IvSize);
            Array.Copy(cipherBytes, IvSize, encryptedData, 0, encryptedData.Length);
            Array.Copy(cipherBytes, cipherBytes.Length - TagSize, tag, 0, TagSize);

            // 解密
            using (var decryptor = aes.CreateDecryptor(key, iv))
            {
                try
                {
                    byte[] decryptedBytes = decryptor.TransformFinalBlock(encryptedData, 0, encryptedData.Length);
                    return Encoding.UTF8.GetString(decryptedBytes);
                }
                catch (Exception ex)
                {
                    throw new SecurityException("Decryption failed - invalid key or corrupted data", ex);
                }
            }
        }
    }

    /// <summary>
    /// 从密码生成 256 位密钥
    /// </summary>
    public static byte[] GenerateKeyFromPassword(string password, string salt)
    {
        var pdb = new Rfc2898DeriveBytes(password, Encoding.UTF8.GetBytes(salt), 10000);
        return pdb.GetBytes(32);
    }
}