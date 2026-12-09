namespace WorkJournal.Domain.Research;
public sealed record CostStressResult(decimal Multiplier,string SignalDigest,string CostDigest,string PortfolioDigest,string Status,int ClosedCycles,int Fills,PerformanceReport Performance);
public static class CostStressResearch
{
    public static CostStressResult[] Run(PortfolioPolicy strategy,ExecutionCostPolicy costs,DateOnly[] sessions,ResearchBar[] bars,ModelSignal[] signals,
        HardeningProtocol protocol,CorporateActionArchive actions,InstrumentSector[] sectors,BenchmarkReturn[] benchmark,CancellationToken cancellationToken=default)
    {
        string identity=WorkJournal.Web.Services.Research.ResearchMath.Digest(signals);
        return protocol.CostMultipliers.Select(multiplier=>{
            cancellationToken.ThrowIfCancellationRequested();
            // Same daily signals and lot policy. Liquidity capacity decreases as stress rises; fills and cash are recomputed.
            var stressed=costs with{Version=costs.Version+"/Stress-"+multiplier.ToString(System.Globalization.CultureInfo.InvariantCulture),
                BuyCommission=costs.BuyCommission*multiplier,SellCommission=costs.SellCommission*multiplier,MinimumCommission=costs.MinimumCommission*multiplier,
                SellTransactionTax=costs.SellTransactionTax*multiplier,Slippage=costs.Slippage*multiplier,ParticipationRate=Math.Min(1,costs.ParticipationRate/multiplier)};
            var result=ResearchPortfolio.Run(strategy,stressed,sessions,bars,signals,protocol,actions,sectors,cancellationToken);
            return new CostStressResult(multiplier,identity,stressed.Digest,result.Digest,result.Status,result.ClosedCycles,result.Portfolio.Trades.Count(t=>t.FilledShares>0),
                PortfolioAnalytics.Calculate(result.Portfolio,benchmark,strategy.InitialCapital));
        }).ToArray();
    }
}
