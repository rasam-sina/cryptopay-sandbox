using CryptoPay;
using System.Security.Cryptography;

public class InvoiceTests
{
    [Theory]
    [InlineData(0, 0, false, "Awaiting")]
    [InlineData(4, 1, false, "Confirming")]
    [InlineData(4, 2, false, "Partial")]
    [InlineData(4, 2, true, "Expired")]
    [InlineData(10, 2, true, "Paid")]
    [InlineData(11, 3, false, "Overpaid")]
    public void ClassifiesSnapshot(int amount, int depth, bool expired, string state)
    {
        Transfer[] payments = amount == 0 ? [] : [new("A", amount, depth)];
        Assert.Equal(state, Invoice.Evaluate(new(10, 2, expired, payments)).State);
    }

    [Fact]
    public void OutOfOrderUpdatesCannotDoubleCount()
    {
        var result = Invoice.Evaluate(new(10, 2, false,
            [new("A", 6, 2), new("A", 6, 1), new("B", 4, 1), new("B", 4, 2)]));
        Assert.Equal(new Summary("Paid", 10, 0, 0, 2), result);
    }

    [Fact]
    public void RejectsConflictingReplay() => Assert.Throws<ArgumentException>(() =>
        Invoice.Evaluate(new(10, 2, false, [new("A", 6, 2), new("A", 7, 2)])));

    [Fact]
    public void RejectsFractionOfMinorUnit() => Assert.Throws<ArgumentException>(() =>
        Invoice.Evaluate(new(1.001m, 1, false, [])));

    [Fact]
    public void DetectsModifiedReceipt()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var signature = Receipt.Sign("Paid", key);
        Assert.True(Receipt.Verify("Paid", signature, key));
        Assert.False(Receipt.Verify("Partial", signature, key));
        Assert.False(Receipt.Verify("Paid", signature, RandomNumberGenerator.GetBytes(32)));
    }
}
