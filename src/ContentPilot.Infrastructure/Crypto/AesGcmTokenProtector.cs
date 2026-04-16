using System.Security.Cryptography;
using System.Text;
using ContentPilot.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Crypto;

internal sealed class AesGcmTokenProtector : ITokenProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const string Prefix = "v1.";

    private readonly Dictionary<string, byte[]> _keys;
    public string ActiveKeyId { get; }

    public AesGcmTokenProtector(IOptions<TokenProtectorOptions> options)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.ActiveKeyId))
            throw new InvalidOperationException("TokenProtection:ActiveKeyId is required.");
        if (opts.Keys.Count == 0)
            throw new InvalidOperationException("TokenProtection:Keys must contain at least one key.");

        _keys = opts.Keys.ToDictionary(kv => kv.Key, kv => DecodeKey(kv.Value));
        if (!_keys.ContainsKey(opts.ActiveKeyId))
            throw new InvalidOperationException($"ActiveKeyId '{opts.ActiveKeyId}' not present in TokenProtection:Keys.");
        ActiveKeyId = opts.ActiveKeyId;
    }

    public string Encrypt(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var key = _keys[ActiveKeyId];
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plain, cipher, tag);

        var combined = new byte[NonceSize + TagSize + cipher.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, combined, NonceSize, TagSize);
        Buffer.BlockCopy(cipher, 0, combined, NonceSize + TagSize, cipher.Length);
        return Prefix + ActiveKeyId + "." + Convert.ToBase64String(combined);
    }

    public string Decrypt(string ciphertext, string keyId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ciphertext);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        if (!_keys.TryGetValue(keyId, out var key))
            throw new InvalidOperationException($"Unknown keyId '{keyId}'.");

        var parts = ciphertext.Split('.', 3);
        if (parts.Length != 3 || parts[0] != "v1")
            throw new InvalidOperationException("Invalid ciphertext envelope.");
        if (!string.Equals(parts[1], keyId, StringComparison.Ordinal))
            throw new InvalidOperationException("Ciphertext keyId mismatch.");

        var bytes = Convert.FromBase64String(parts[2]);
        if (bytes.Length < NonceSize + TagSize)
            throw new InvalidOperationException("Ciphertext too short.");

        var nonce = new byte[NonceSize];
        var tag = new byte[TagSize];
        var cipherLen = bytes.Length - NonceSize - TagSize;
        var cipher = new byte[cipherLen];
        Buffer.BlockCopy(bytes, 0, nonce, 0, NonceSize);
        Buffer.BlockCopy(bytes, NonceSize, tag, 0, TagSize);
        Buffer.BlockCopy(bytes, NonceSize + TagSize, cipher, 0, cipherLen);

        var plain = new byte[cipherLen];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private static byte[] DecodeKey(string b64)
    {
        var bytes = Convert.FromBase64String(b64);
        if (bytes.Length != 32)
            throw new InvalidOperationException("Token protection keys must be 32 bytes (256-bit), base64-encoded.");
        return bytes;
    }
}
