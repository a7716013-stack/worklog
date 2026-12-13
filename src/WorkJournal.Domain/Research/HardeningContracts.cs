using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record TradeSamplePolicy(string Version="ClosedPositionCycles-v1",int MinimumClosedCycles=20,int MinimumInstruments=5,decimal MinimumCoverage=.9m);
public sealed record RebalancePolicy(string Version="PortfolioRebalance-v2",string Allocation="EqualWeight",bool AllowOddLots=true,
    int OrderExpirySessions=3,int SettlementSessions=2,bool ReuseUnsettledProceeds=false,int VolatilityLookback=60,
    decimal WeightTolerance=.005m,decimal CashReserve=.02m,string FillPolicy="ConservativeDailyOpen-v1")
{
    public Dictionary<string,decimal> RiskBudgets {get;init;}=new();
}
public sealed record RiskPolicy(string Version="DailyHistoricalRisk-v1",int Lookback=60,int MinimumObservations=40,
    decimal Confidence=.95m,decimal MaxExposure=.95m,decimal MaxPosition=.2m,decimal MaxSector=.4m,
    decimal MaxDrawdown=.2m,decimal MaxParticipation=.01m,bool ReduceOnBreach=true);
public sealed record RobustPolicy(string Version="RobustDevelopmentObjective-v1",int Seed=336,int BlockLength=20,int Replications=100,
    int PerturbationStep=5,decimal FoldPenalty=20,decimal ConcentrationPenalty=10,decimal TurnoverPenalty=.1m);
public sealed record HardeningProtocol(string Version,DateTimeOffset RegisteredAt,DateTimeOffset StartedAt,TradeSamplePolicy Samples,
    RebalancePolicy Rebalance,RiskPolicy Risk,RobustPolicy Robust,decimal[] CostMultipliers)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Digest=>ResearchMath.Digest(this);
    public void Validate() {
        if(Version.StartsWith("Phase4W2",StringComparison.Ordinal))TradeSamplePolicyFloor.RequirePolicyFloor(Samples);
        if(RegisteredAt>=StartedAt||Samples.MinimumClosedCycles<1||Samples.MinimumInstruments<1||Samples.MinimumCoverage is <=0 or >1||
           Rebalance.Allocation is not ("EqualWeight" or "ScoreWeighted" or "RankWeighted" or "InverseVolatility" or "RiskBudget")||
           Rebalance.OrderExpirySessions<1||Rebalance.SettlementSessions<0||Rebalance.VolatilityLookback<2||Rebalance.WeightTolerance is <0 or >=1||
           Rebalance.CashReserve is <0 or >=1||Rebalance.FillPolicy!="ConservativeDailyOpen-v1"||Rebalance.RiskBudgets.Any(x=>x.Value<=0)||
           Risk.Lookback<2||Risk.MinimumObservations<2||Risk.MinimumObservations>Risk.Lookback||Risk.Confidence is <=0 or >=1||
           Risk.MaxExposure is <=0 or >1||Risk.MaxPosition is <=0 or >1||Risk.MaxSector is <=0 or >1||Risk.MaxDrawdown is <=0 or >=1||Risk.MaxParticipation is <=0 or >1||
           Robust.BlockLength<1||Robust.Replications is <2 or >10000||Robust.PerturbationStep<1||Robust.FoldPenalty<0||Robust.ConcentrationPenalty<0||Robust.TurnoverPenalty<0||
           CostMultipliers.Length==0||CostMultipliers.Any(m=>m<=0||m>10)||CostMultipliers.Distinct().Count()!=CostMultipliers.Length)
            throw new ArgumentException("INVALID_PREREGISTERED_HARDENING_PROTOCOL");
    }
}
public sealed record InstrumentSector(string Instrument,string Sector,DateOnly From,DateOnly To,DateTimeOffset AvailableAt);
public sealed record ExecutionRejection(DateOnly Date,string ModelIdentity,string Instrument,string Stage,string Unit,string PrimaryReason,string[] AdditionalReasons,string? OrderId);
public sealed record FunnelStage(DateOnly Date,string ModelIdentity,string DatasetIdentity,string Stage,string Unit,int InputCount,int PassedCount,int RejectedCount,
    string? PrimaryRejectionReason,string[] AdditionalRejectionReasons,string EvidenceDigest);
public sealed record ScoreDistribution(DateOnly Date,string ModelIdentity,int Universe,int Complete,decimal? Minimum,decimal? Median,decimal? Maximum,
    decimal? ThresholdPassRate,int SignalCount,int OrderCount,int FillCount,bool NoTradeDay);
public sealed record RebalanceRow(DateOnly Date,string Instrument,decimal TargetWeight,decimal? ActualWeight,long TargetShares,long ActualShares,long RebalanceDelta,decimal ResidualCash,string Reason);
public sealed record ExecutionOrder(string Id,DateOnly DecisionDate,string Instrument,string Side,long RequestedShares,long FilledShares,string Status,string Reason);
public sealed record SettlementEntry(DateOnly TradeDate,DateOnly? SettlementDate,decimal Amount,string Reference);
public sealed record CorporateCashFlow(DateOnly Date,string ActionId,string Instrument,string Kind,decimal Amount,long Shares,string Reason);
public sealed record DailyAccounting(DateOnly Date,decimal SettledCash,decimal UnsettledSaleProceeds,decimal CashReceivables,decimal StockReceivableValue,
    decimal StockReceivableBasis,decimal? MarketValue,decimal? Equity,decimal? EquityReconciliationDifference);
public sealed record DailyRisk(DateOnly Date,NumericMetric Exposure,NumericMetric Concentration,Dictionary<string,decimal?> Sectors,NumericMetric CashRatio,
    NumericMetric Volatility,NumericMetric Drawdown,NumericMetric LiquidityRisk,NumericMetric HistoricalVaR,NumericMetric ExpectedShortfall,
    string[] Breaches,bool ReductionSignal,string ExecutionStatus);
public sealed record HardenedPortfolio(PortfolioResult Portfolio,ExecutionOrder[] Orders,RebalanceRow[] Rebalance,SettlementEntry[] Settlements,
    CorporateCashFlow[] CorporateActions,DailyAccounting[] Accounting,DailyRisk[] Risk,ExecutionRejection[] Rejections,int ClosedCycles,int UniqueInstruments,decimal Coverage,string Status,string Digest);
public static class ResearchValidity
{
    public static string Classify(TradeSamplePolicy policy,int fills,int closed,int instruments,decimal coverage,bool failed=false,bool dataBlocked=false)=>
        failed?"FAILED_EXECUTION":dataBlocked?"BLOCKED_BY_DATA":coverage<policy.MinimumCoverage?"INSUFFICIENT_COVERAGE":fills==0?"COMPLETED_NO_TRADES":
        closed<policy.MinimumClosedCycles||instruments<policy.MinimumInstruments?"INSUFFICIENT_TRADES":"COMPLETED_VALID";
}
