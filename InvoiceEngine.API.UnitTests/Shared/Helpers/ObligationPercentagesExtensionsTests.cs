namespace InvoiceEngine.API.UnitTests.Shared.Helpers;

public class ObligationPercentagesExtensionsTests
{
    [Fact]
    public void ToOwedAmounts_ShouldApplyPercentageToEachPair()
    {
        // Arrange
        var percentages = new Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>
        {
            { (InvoiceSubject.Buyer, InvoiceSubject.Seller), 30 },
            { (InvoiceSubject.Seller, InvoiceSubject.Buyer), 70 }
        };

        // Act
        var result = percentages.ToOwedAmounts(1000m);

        // Assert
        result.Should()
            .BeEquivalentTo(new Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>
            {
                { (InvoiceSubject.Buyer, InvoiceSubject.Seller), 300m },
                { (InvoiceSubject.Seller, InvoiceSubject.Buyer), 700m }
            });
    }

    [Fact]
    public void ToOwedAmounts_ShouldReturnZeroForZeroPercentage()
    {
        // Arrange
        var percentages = new Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>
        {
            { (InvoiceSubject.Buyer, InvoiceSubject.Seller), 0 },
            { (InvoiceSubject.Seller, InvoiceSubject.Buyer), 100 }
        };

        // Act
        var result = percentages.ToOwedAmounts(500m);

        // Assert
        result[(InvoiceSubject.Buyer, InvoiceSubject.Seller)].Should().Be(0m);
        result[(InvoiceSubject.Seller, InvoiceSubject.Buyer)].Should().Be(500m);
    }

    [Fact]
    public void ToOwedAmounts_ShouldReturnEmptyForEmptyInput()
    {
        // Act
        var result = new Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>()
            .ToOwedAmounts(1000m);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToOwedAmounts_ShouldNotModifySourceDictionary()
    {
        // Arrange
        var key = (From: InvoiceSubject.Buyer, To: InvoiceSubject.Seller);
        var percentages = new Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>
        {
            { key, 50 }
        };

        // Act
        var result = percentages.ToOwedAmounts(200m);

        // Assert
        result.Should().NotBeSameAs(percentages);
        percentages[key].Should().Be(50m);
        result[key].Should().Be(100m);
    }
}
