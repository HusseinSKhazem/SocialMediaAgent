namespace ContentPilot.Application.Abstractions;

public interface ITokenProtector
{
    string ActiveKeyId { get; }
    string Encrypt(string plaintext);
    string Decrypt(string ciphertext, string keyId);
}
