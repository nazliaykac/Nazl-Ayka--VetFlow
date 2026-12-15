using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace VetFlow.Services;

/// <summary>
/// JWT imzalama anahtarını kaynak koda veya appsettings.json'a gömmeden yönetir.
/// Önce ortam değişkeni / User Secrets ("Jwt:Key") okunur; tanımlı değilse
/// çalışma anında bellek içi kriptografik anahtar üretilir.
/// </summary>
public class JwtKeyProvider
{
    public string Issuer { get; }
    public string Audience { get; }
    public SymmetricSecurityKey SigningKey { get; }

    public JwtKeyProvider(IConfiguration configuration)
    {
        Issuer = configuration["Jwt:Issuer"] ?? "VetFlow";
        Audience = configuration["Jwt:Audience"] ?? "VetFlowClients";

        var configuredKey = configuration["Jwt:Key"];
        byte[] keyBytes;

        if (!string.IsNullOrWhiteSpace(configuredKey) && Encoding.UTF8.GetByteCount(configuredKey) >= 32)
        {
            keyBytes = Encoding.UTF8.GetBytes(configuredKey);
        }
        else
        {
            keyBytes = RandomNumberGenerator.GetBytes(32);
        }

        SigningKey = new SymmetricSecurityKey(keyBytes);
    }
}
