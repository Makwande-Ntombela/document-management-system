using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.Services;

public static class FinancialCalculator
{
    // Credit notes always reduce totals, invoices always add
    public static decimal? Signed(DocumentType type, decimal? amount)
    {
        if (amount is null) return null;

        var value = Math.Abs(amount.Value);

        return type == DocumentType.CreditNote ? -value : value;
    }
}