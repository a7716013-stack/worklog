namespace WorkJournal.Domain.Research;

// In-process capability provided by the application after authority/PIT checks. Never deserialized.
public sealed class ControlledDevelopmentContext(HardeningProtocol protocol,ModelPartitionPlan partitions,
    Func<DateOnly[],ResearchBar[],ModelSignal[],HardenedPortfolio> execute,
    Func<string,ModelFold,ModelPredictiveMetrics,HardenedPortfolio,HardenedPortfolio,ResearchGateEvidenceSet> verify)
{
    public HardeningProtocol Protocol {get;}=protocol;
    public ModelPartitionPlan Partitions {get;}=partitions;
    public Dictionary<string,ResearchGateEvidenceSet> Gates {get;}=new(StringComparer.Ordinal);
    public HardenedPortfolio Execute(DateOnly[] sessions,ResearchBar[] bars,ModelSignal[] signals) {
        TradeSamplePolicyFloor.RequirePolicyFloor(Protocol.Samples);return execute(sessions,bars,signals);
    }
    public ResearchGateEvidenceSet Verify(string id,ModelFold fold,ModelPredictiveMetrics metrics,HardenedPortfolio run,HardenedPortfolio replay)=>verify(id,fold,metrics,run,replay);
}
