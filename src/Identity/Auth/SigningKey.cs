using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace MiniTube.Identity.Auth;

/// <summary>
/// The RSA key pair Identity signs tokens with. The private key never leaves this service;
/// the public half is published at /.well-known/jwks.json so other services can check signatures
/// without calling Identity for every request.
/// </summary>
public sealed class SigningKey
{
    public SigningKey(string pemPath)
    {
        var rsa = RSA.Create();
        if (File.Exists(pemPath))
        {
            rsa.ImportFromPem(File.ReadAllText(pemPath));
        }
        else
        {
            // First start: create a key and save it, so tokens stay valid across restarts.
            rsa.KeySize = 2048;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pemPath))!);
            File.WriteAllText(pemPath, rsa.ExportPkcs8PrivateKeyPem());
        }

        Key = new RsaSecurityKey(rsa);
        // Key id = RFC 7638 thumbprint of the public key: the same key always gets the same id.
        Key.KeyId = Base64UrlEncoder.Encode(Key.ComputeJwkThumbprint());
        Credentials = new SigningCredentials(Key, SecurityAlgorithms.RsaSha256);

        var publicParameters = rsa.ExportParameters(includePrivateParameters: false);
        PublicJwk = new PublicJsonWebKey(
            Kty: "RSA",
            Use: "sig",
            Alg: SecurityAlgorithms.RsaSha256,
            Kid: Key.KeyId,
            N: Base64UrlEncoder.Encode(publicParameters.Modulus),
            E: Base64UrlEncoder.Encode(publicParameters.Exponent));
    }

    public RsaSecurityKey Key { get; }

    public SigningCredentials Credentials { get; }

    public PublicJsonWebKey PublicJwk { get; }
}

/// <summary>The public part of the key, in JSON Web Key format (RFC 7517).</summary>
public record PublicJsonWebKey(string Kty, string Use, string Alg, string Kid, string N, string E);
