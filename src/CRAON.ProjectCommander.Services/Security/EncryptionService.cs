using System.Security.Cryptography;
using System.Text;

namespace CRAON.ProjectCommander.Services.Security;

public static class EncryptionService
{
    // Optional entropy for additional security (unique to this app)
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("CRAON-ProjectCommander-Secure");

    public static string? Protect(string? clearText)
    {
        if (string.IsNullOrEmpty(clearText)) return null;

        try
        {
            var clearBytes = Encoding.UTF8.GetBytes(clearText);
            var encryptedBytes = ProtectedData.Protect(clearBytes, Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encryptedBytes);
        }
        catch
        {
            return null;
        }
    }

    public static string? Unprotect(string? encryptedText)
    {
        if (string.IsNullOrEmpty(encryptedText)) return null;

        try
        {
            var encryptedBytes = Convert.FromBase64String(encryptedText);
            var clearBytes = ProtectedData.Unprotect(encryptedBytes, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(clearBytes);
        }
        catch
        {
            // Fallback: return original text if decryption fails (handling legacy plaintext tokens)
            return encryptedText;
        }
    }
}
