using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CryptoPay;

public sealed record Transfer(string Id, decimal Amount, int Confirmations);
public sealed record Preview(decimal Due, int Required, bool Expired, Transfer[] Transfers);
public sealed record Summary(string State, decimal Settled, decimal Pending, decimal Remaining, int Replays);

public static class Invoice
{
    // Each row is an observation of a transfer, not necessarily a new payment.
    public static Summary Evaluate(Preview input)
    {
        if (!ValidAmount(input.Due) || input.Required is < 1 or > 12)
            throw new ArgumentException("Enter a positive invoice total and 1 to 12 confirmations.");
        if (input.Transfers is null or { Length: > 50 })
            throw new ArgumentException("Supply up to 50 observations.");

        var latest = new Dictionary<string, Transfer>(StringComparer.Ordinal);
        foreach (var tx in input.Transfers)
        {
            if (tx is null || !Regex.IsMatch(tx.Id ?? "", @"\A[A-Za-z0-9-]{1,24}\z") ||
                !ValidAmount(tx.Amount) || tx.Confirmations is < 0 or > 100)
                throw new ArgumentException("Check the transfer ID, amount and confirmation count.");

            if (latest.TryGetValue(tx.Id!, out var previous))
            {
                if (previous.Amount != tx.Amount)
                    throw new ArgumentException("A repeated transfer ID cannot change amount.");
                if (previous.Confirmations >= tx.Confirmations) continue;
            }
            latest[tx.Id!] = tx;
        }

        var settled = latest.Values.Where(x => x.Confirmations >= input.Required).Sum(x => x.Amount);
        var pending = latest.Values.Sum(x => x.Amount) - settled;
        var state = settled > input.Due ? "Overpaid"
            : settled == input.Due ? "Paid"
            : input.Expired ? "Expired"
            : pending > 0 ? "Confirming"
            : settled > 0 ? "Partial" : "Awaiting";
        return new(state, settled, pending, Math.Max(0, input.Due - settled),
            input.Transfers.Length - latest.Count);
    }

    private static bool ValidAmount(decimal amount) =>
        amount is > 0 and <= 1_000_000 && decimal.Round(amount, 2) == amount;
}

public static class Receipt
{
    public static string Sign(string body, byte[] key) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(body)));

    public static bool Verify(string body, string signature, byte[] key) =>
        signature.Length == 64 && CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Sign(body, key)), Encoding.ASCII.GetBytes(signature));
}
