using System.Security.Cryptography;
using System.Text;

namespace Keystone.Api.Infrastructure.Auth.ApiKey;

public static class ApiKeyHasher
{
    public static string Hash(string plainText)
    {
        var bytes = Encoding.UTF8.GetBytes(plainText);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}