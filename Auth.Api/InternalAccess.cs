using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

public static class InternalAccess
{
    public static bool IsValid(HttpRequest request, IConfiguration config)
    {
        var expected = config["Internal:Key"] ?? "";
        var supplied = request.Headers["X-Service-Key"].ToString();
        return expected.Length >= 32 && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied));
    }
    public static void Configure(HttpClient client, IConfiguration config, string name)
    {
        client.BaseAddress = new Uri(config[$"Services:{name}"]!);
        client.Timeout = TimeSpan.FromSeconds(config.GetValue("Services:TimeoutSeconds", 5));
        client.DefaultRequestHeaders.Add("X-Service-Key", config["Internal:Key"]!);
    }
    public static void Validate(IConfiguration config)
    {
        // Validate Internal:Key configuration; minimum 32 characters required
        if ((config["Internal:Key"] ?? "").Length < 32)
            throw new InvalidOperationException("Configure Internal:Key (mínimo 32 caracteres).");
    }
}
