using PriorityTicket.Domain.Interfaces.Services;
using System.Security.Cryptography;

namespace PriorityTicket.Infra.Security;

/// <summary>
/// Serviço para hash e validação de senhas (PBKDF2-SHA256, 10.000 iterações, salt de 16 bytes)
/// </summary>
public class PasswordService : IPasswordService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 10000;

    /// <summary>
    /// Gera o hash da senha no formato Base64(salt + hash)
    /// </summary>
    public string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Senha é obrigatória.", nameof(password));

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        return Convert.ToBase64String(salt.Concat(hash).ToArray());
    }

    /// <summary>
    /// Valida uma senha contra o hash armazenado (comparação em tempo constante)
    /// </summary>
    public bool VerifyPassword(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hash))
            return false;

        try
        {
            var hashBytes = Convert.FromBase64String(hash);
            if (hashBytes.Length != SaltSize + HashSize)
                return false;

            var salt = hashBytes.AsSpan(0, SaltSize).ToArray();
            var expected = hashBytes.AsSpan(SaltSize, HashSize);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
