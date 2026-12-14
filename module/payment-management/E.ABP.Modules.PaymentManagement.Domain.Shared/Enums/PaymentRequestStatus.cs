namespace E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;

public enum PaymentRequestStatus
{
    Pending = 0,
    Paid = 1,
    Failed = 2,
    Cancelled = 3,
    Refunded = 4
}
