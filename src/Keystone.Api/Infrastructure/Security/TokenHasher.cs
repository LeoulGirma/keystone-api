using System.Security.Cryptography;
using System.Text;

namespace Keystone.Api.Infrastructure.Security;

public static class TokenHasher
{
    public static string Hash(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}