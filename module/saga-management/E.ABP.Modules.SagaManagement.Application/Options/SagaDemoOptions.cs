using E.ABP.Modules.SagaManagement.Domain.Shared;

namespace E.ABP.Modules.SagaManagement.Application.Options;

public class SagaDemoOptions
{
    public string PubSubName { get; set; } = SagaTopics.DefaultPubSub;
}
