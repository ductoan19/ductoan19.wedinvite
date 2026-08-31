using System.Security.Cryptography;

namespace WedInvite.Web.Data;

public static class SlugGenerator
{
    public const string Alphabet = "23456789bcdfghjkmnpqrstvwxz";

    public static string Create(int length = 8)
    {
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new string(chars);
    }
}
