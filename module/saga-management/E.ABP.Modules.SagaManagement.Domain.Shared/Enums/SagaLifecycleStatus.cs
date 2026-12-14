namespace E.ABP.Modules.SagaManagement.Domain.Shared.Enums;

public enum SagaLifecycleStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Compensating = 3,
    Compensated = 4,
    Failed = 5
}
