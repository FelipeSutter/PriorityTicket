namespace PriorityTicket.Infra.Security;

using PriorityTicket.Domain.Interfaces.Services;
using System.Security.Cryptography;

/// <summary>
/// Serviço para hash e validação de senhas
/// </summary>
public class PasswordService : IPasswordService
{
    /// <summary>
    /// Gera um hash da senha usando PBKDF2
    /// </summary>
    public string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Senha é obrigatória.", nameof(password));

        using (var rng = new Rfc2898DeriveBytes(password, 16, 10000, HashAlgorithmName.SHA256))
        {
            var salt = rng.Salt;
            var hash = rng.GetBytes(32);

            var hashBytes = new byte[48];
            Array.Copy(salt, 0, hashBytes, 0, 16);
            Array.Copy(hash, 0, hashBytes, 16, 32);

            return Convert.ToBase64String(hashBytes);
        }
    }

    /// <summary>
    /// Valida uma senha contra um hash
    /// </summary>
    public bool VerifyPassword(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Senha é obrigatória.", nameof(password));
        if (string.IsNullOrWhiteSpace(hash))
            throw new ArgumentException("Hash é obrigatório.", nameof(hash));

        try
        {
            var hashBytes = Convert.FromBase64String(hash);
            var salt = new byte[16];
            Array.Copy(hashBytes, 0, salt, 0, 16);

            using (var rng = new Rfc2898DeriveBytes(password, salt, 10000, HashAlgorithmName.SHA256))
            {
                var hashToCompare = rng.GetBytes(32);

                for (int i = 0; i < 32; i++)
                {
                    if (hashBytes[i + 16] != hashToCompare[i])
                        return false;
                }

                return true;
            }
        }
        catch
        {
            return false;
        }
    }
}
