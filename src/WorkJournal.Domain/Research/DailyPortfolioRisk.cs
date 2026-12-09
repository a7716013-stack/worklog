using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public static class DailyPortfolioRisk
{
    public static DailyRisk Calculate(EquitySnapshot current,EquitySnapshot[] history,ResearchBar[] bars,InstrumentSector[] sectors,RiskPolicy policy)
    {
        NumericMetric M(decimal? value,string reason="INSUFFICIENT_HISTORY_OR_VALUATION")=>new(value,value.HasValue?null:reason);
        var valid=current.Equity is >0&&current.Positions.All(p=>p.MarketValue.HasValue);
        decimal? exposure=valid?current.MarketValue/current.Equity:null;
        decimal? concentration=valid?(current.Positions.Length==0?0:current.Positions.Max(p=>p.MarketValue)/current.Equity):null;
        var sectorWeights=new Dictionary<string,decimal?>();bool missingSector=false;
        foreach(var position in current.Positions) {
            var known=sectors.Where(s=>s.Instrument==position.Instrument&&s.From<=current.Date&&s.To>=current.Date&&s.AvailableAt<=new DateTimeOffset(current.Date.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero)).OrderByDescending(s=>s.AvailableAt).FirstOrDefault();
            var name=known?.Sector??"UNKNOWN";if(known is null)missingSector=true;
            sectorWeights[name]=sectorWeights.GetValueOrDefault(name,0)+(valid?position.MarketValue/current.Equity:null);
        }
        var window=history.Where(e=>e.Date<=current.Date).OrderByDescending(e=>e.Date).Take(policy.Lookback).ToArray();
        var returns=window.Where(e=>e.DailyReturn.HasValue).Select(e=>e.DailyReturn!.Value).ToArray();
        bool enough=returns.Length>=policy.MinimumObservations&&returns.Length==window.Length;
        decimal? volatility=enough?ResearchMath.StdDev(returns)*(decimal)Math.Sqrt(252):null;
        var losses=returns.Select(x=>-x).Order().ToArray();decimal? var=enough?Math.Max(0,ResearchMath.Percentile(losses,policy.Confidence)!.Value):null;
        decimal? es=var.HasValue?Math.Max(0,losses.Where(x=>x>=var.Value).DefaultIfEmpty(0).Average()):null;
        var liquidation=current.Positions.Select(p=>{var b=bars.SingleOrDefault(b=>b.Date==current.Date&&b.Instrument==p.Instrument);return b is null||b.Volume<=0?(decimal?)null:p.Shares/(b.Volume*policy.MaxParticipation);}).ToArray();
        decimal? liquidity=liquidation.Any(x=>x is null)?null:liquidation.DefaultIfEmpty(0).Max();
        var breaches=new List<string>();if(exposure>policy.MaxExposure)breaches.Add("MARK_TO_MARKET_EXPOSURE");if(concentration>policy.MaxPosition)breaches.Add("MARK_TO_MARKET_POSITION");
        if(sectorWeights.Any(x=>x.Key!="UNKNOWN"&&x.Value>policy.MaxSector))breaches.Add("MARK_TO_MARKET_SECTOR");
        if(current.Drawdown>policy.MaxDrawdown)breaches.Add("DRAWDOWN");if(missingSector)breaches.Add("SECTOR_DATA_UNAVAILABLE");if(!valid)breaches.Add("VALUATION_UNAVAILABLE");
        return new(current.Date,M(exposure),M(concentration),sectorWeights,M(valid?current.Cash/current.Equity:null),M(volatility),M(current.Drawdown),M(liquidity),M(var),M(es),
            breaches.ToArray(),policy.ReduceOnBreach&&breaches.Count>0,"SIGNAL_ONLY_NEXT_SESSION_EXECUTION_NOT_GUARANTEED");
    }
}
