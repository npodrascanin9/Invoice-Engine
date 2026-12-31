namespace InvoiceEngine.API.Shared.Helpers;

public static class ObligationPercentagesExtensions
{
    public static Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal> ToOwedAmounts(
        this Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal> obligationRules,
        decimal amount)
    {
        return obligationRules.ToDictionary(
            pair => pair.Key,
            pair => PercentageCalculator.ApplyPercentage(amount, pair.Value));
    }
}
