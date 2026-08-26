using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace NoteManager.Services;

/// <summary>
/// 单个笔记的内容加密（AES-256-GCM）。
/// 加密后的文件内容以固定魔数头开头，其余为 salt‖iv‖tag‖密文 的 Base64；
/// 密钥由密码经 PBKDF2-SHA256 派生；解密时 GCM 认证标签校验失败即视为密码错误。
/// </summary>
public static class NoteCryptoService
{
    /// <summary>加密文件内容头，用于识别加密笔记。</summary>
    public const string Header = "NoteManagerEnc1:";

    private const int SaltSize = 16;
    private const int IvSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    /// <summary>用密码加密明文，返回带头的密文文本。</summary>
    public static string Encrypt(string plaintext, string password)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var iv = RandomNumberGenerator.GetBytes(IvSize);
        var key = DeriveKey(password, salt);

        var cipher = new byte[plainBytes.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(key, TagSize))
            aes.Encrypt(iv, plainBytes, cipher, tag);

        var payload = new byte[SaltSize + IvSize + TagSize + cipher.Length];
        Buffer.BlockCopy(salt, 0, payload, 0, SaltSize);
        Buffer.BlockCopy(iv, 0, payload, SaltSize, IvSize);
        Buffer.BlockCopy(tag, 0, payload, SaltSize + IvSize, TagSize);
        Buffer.BlockCopy(cipher, 0, payload, SaltSize + IvSize + TagSize, cipher.Length);

        return Header + Convert.ToBase64String(payload);
    }

    /// <summary>解密加密内容；密码错误或内容损坏时返回 null。</summary>
    public static string? Decrypt(string content, string password)
    {
        try
        {
            if (!content.StartsWith(Header, StringComparison.Ordinal))
                return null;

            var payload = Convert.FromBase64String(content.Substring(Header.Length));
            if (payload.Length < SaltSize + IvSize + TagSize)
                return null;

            var salt = new byte[SaltSize];
            var iv = new byte[IvSize];
            var tag = new byte[TagSize];
            Buffer.BlockCopy(payload, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(payload, SaltSize, iv, 0, IvSize);
            Buffer.BlockCopy(payload, SaltSize + IvSize, tag, 0, TagSize);

            var cipher = new byte[payload.Length - SaltSize - IvSize - TagSize];
            Buffer.BlockCopy(payload, SaltSize + IvSize + TagSize, cipher, 0, cipher.Length);

            var key = DeriveKey(password, salt);
            var plain = new byte[cipher.Length];
            using (var aes = new AesGcm(key, TagSize))
                aes.Decrypt(iv, cipher, tag, plain); // 认证失败抛出 CryptographicException

            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>快速判断文件是否为加密笔记（只读文件头，不加载全文）。</summary>
    public static bool IsEncryptedFile(string filePath)
    {
        try
        {
            using var fs = File.OpenRead(filePath);
            if (fs.Length < Header.Length)
                return false;
            var buf = new byte[Header.Length];
            var read = 0;
            while (read < Header.Length)
            {
                var n = fs.Read(buf, read, Header.Length - read);
                if (n <= 0) break;
                read += n;
            }
            return read == Header.Length && Encoding.ASCII.GetString(buf) == Header;
        }
        catch
        {
            return false;
        }
    }

    private static byte[] DeriveKey(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
}
