namespace InvoiceEngine.API.Features.Invoices.Strategies;

public class ExwIncotermRuleObligationStrategy :
    IIncotermRuleObligationStrategy
{
    public IncotermRule IncotermRule
        => IncotermRule.EXW;

    private Dictionary<InvoiceItemTypeCode, Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>> _map =
        new()
        {
            {
                InvoiceItemTypeCode.SellGoods,
                new()
                {
                    { (From: InvoiceSubject.Buyer, To: InvoiceSubject.Seller), 100 },
                    { (From: InvoiceSubject.Seller, To: InvoiceSubject.Buyer), 0 }
                }
            },
            {
                InvoiceItemTypeCode.Transport,
                new()
                {
                    { (From: InvoiceSubject.Buyer, To: InvoiceSubject.Seller), 100 },
                    { (From: InvoiceSubject.Seller, To: InvoiceSubject.Buyer), 0 }
                }
            },
            {
                InvoiceItemTypeCode.Insurance,
                new()
                {
                    { (From: InvoiceSubject.Buyer, To: InvoiceSubject.Seller), 100 },
                    { (From: InvoiceSubject.Seller, To: InvoiceSubject.Buyer), 0 }
                }
            }
        };

    public Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal> ResolveIncotermObligation(
        InvoiceItemTypeCode invoiceItemType, 
        decimal amount,
        Dictionary<InvoiceItemTypeCode, Dictionary<(InvoiceSubject From, InvoiceSubject To), decimal>> customIncotermRules = null)
    {
        return _map[invoiceItemType].ToOwedAmounts(amount);
    }
}
