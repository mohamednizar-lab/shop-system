namespace ShopSystem.API.DTOs;

public class CustomerDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public double CurrentDebt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CustomerCreateDto
{
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
}

public class CustomerUpdateDto
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
}

public class CustomerProfileDto
{
    public CustomerDto Customer { get; set; } = null!;
    public List<SaleDto> Sales { get; set; } = new();
    public List<CustomerPaymentDto> Payments { get; set; } = new();
    public CustomerDebtSummaryDto DebtSummary { get; set; } = null!;
}

public class CustomerDebtSummaryDto
{
    public int InvoiceCount { get; set; }
    public double TotalInvoiced { get; set; }
    public double TotalPaidAtInvoice { get; set; }
    public double TotalPayments { get; set; }
    public double TotalOutstanding { get; set; }
}
