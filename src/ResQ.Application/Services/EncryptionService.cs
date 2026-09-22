using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace ResQ.Application.Services;

public class EncryptionService
{
    private readonly byte[] _key;

    public EncryptionService(string key)
    {
        // La clave se normaliza a 32 bytes (256 bits) para AES-256
        var keyBytes = Encoding.UTF8.GetBytes(key);
        _key = new byte[32];
        Array.Copy(keyBytes, _key, Math.Min(keyBytes.Length, 32));
    }

    /// <summary>
    /// Encripta un texto con AES-256-CBC. Devuelve Base64(IV + CipherText).
    /// Si el valor ya está encriptado o es nulo, lo retorna sin cambios.
    ///
    /// NotNullIfNotNull deja explícito el contrato real: la salida sólo es nula
    /// cuando la entrada lo es. Sin eso el compilador asume que siempre puede
    /// devolver null y marca CS8601 en cada asignación a una propiedad no
    /// nullable, ruido que termina tapando advertencias que sí importan.
    /// </summary>
    [return: NotNullIfNotNull(nameof(plainText))]
    public string? Encrypt(string? plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return plainText;
        if (IsEncrypted(plainText)) return plainText;

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        // Prefijo "ENC:" para identificar valores encriptados
        var combined = new byte[aes.IV.Length + cipherBytes.Length];
        Array.Copy(aes.IV, 0, combined, 0, aes.IV.Length);
        Array.Copy(cipherBytes, 0, combined, aes.IV.Length, cipherBytes.Length);

        return "ENC:" + Convert.ToBase64String(combined);
    }

    /// <summary>
    /// Desencripta un texto encriptado con Encrypt(). Si no está encriptado, lo retorna tal cual.
    /// Igual que Encrypt: sólo devuelve null si recibe null.
    /// </summary>
    [return: NotNullIfNotNull(nameof(cipherText))]
    public string? Decrypt(string? cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return cipherText;
        if (!IsEncrypted(cipherText)) return cipherText; // dato legado sin encriptar

        try
        {
            var base64 = cipherText[4..]; // quitar prefijo "ENC:"
            var combined = Convert.FromBase64String(base64);

            using var aes = Aes.Create();
            aes.Key = _key;

            var iv = new byte[aes.BlockSize / 8];
            var cipher = new byte[combined.Length - iv.Length];
            Array.Copy(combined, 0, iv, 0, iv.Length);
            Array.Copy(combined, iv.Length, cipher, 0, cipher.Length);

            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor();
            var plainBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            // Si falla la desencriptación, devolver el valor original (dato legado)
            return cipherText;
        }
    }

    private static bool IsEncrypted(string value) => value.StartsWith("ENC:");

    // Marca al inicio de un archivo cifrado. Cumple el mismo papel que "ENC:"
    // en los textos: distinguir lo cifrado de un archivo viejo guardado en claro.
    private static readonly byte[] MarcaArchivo = "RQE1"u8.ToArray();

    /// <summary>
    /// Cifra un archivo con AES-256-CBC: marca + IV + contenido cifrado.
    /// Si ya viene cifrado lo devuelve igual, asi que se puede aplicar dos veces.
    /// </summary>
    public byte[] EncryptBytes(byte[] contenido)
    {
        if (EstaCifrado(contenido)) return contenido;

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();
        using var encryptor = aes.CreateEncryptor();
        var cifrado = encryptor.TransformFinalBlock(contenido, 0, contenido.Length);

        return [.. MarcaArchivo, .. aes.IV, .. cifrado];
    }

    /// <summary>Descifra un archivo de EncryptBytes. Un archivo viejo sin cifrar vuelve tal cual.</summary>
    public byte[] DecryptBytes(byte[] contenido)
    {
        if (!EstaCifrado(contenido)) return contenido;

        using var aes = Aes.Create();
        aes.Key = _key;
        var largoIv = aes.BlockSize / 8;
        aes.IV = contenido[MarcaArchivo.Length..(MarcaArchivo.Length + largoIv)];
        using var decryptor = aes.CreateDecryptor();
        var desde = MarcaArchivo.Length + largoIv;
        return decryptor.TransformFinalBlock(contenido, desde, contenido.Length - desde);
    }

    private static bool EstaCifrado(byte[] contenido) =>
        contenido.Length > MarcaArchivo.Length && contenido.AsSpan(0, MarcaArchivo.Length).SequenceEqual(MarcaArchivo);
}
