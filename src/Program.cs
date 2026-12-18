using CryptoPay;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 32_768);
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// Receipts are ephemeral. No signing material is sent to the browser.
var signingKey = RandomNumberGenerator.GetBytes(32);
app.MapPost("/preview", (Preview input) =>
{
    try
    {
        var result = Invoice.Evaluate(input);
        var payload = System.Text.Json.JsonSerializer.Serialize(new
        {
            invoice = "INV-2048", currency = "DEMO", result.State, result.Settled
        });
        var signature = Receipt.Sign(payload, signingKey);
        return Results.Ok(new { result, payload, signature, verified = Receipt.Verify(payload, signature, signingKey) });
    }
    catch (ArgumentException e)
    {
        return Results.BadRequest(new { error = e.Message });
    }
});

app.Run();
