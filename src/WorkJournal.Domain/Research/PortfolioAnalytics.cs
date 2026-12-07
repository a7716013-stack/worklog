using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record NumericMetric(decimal? Value,string? Reason);
public sealed record PerformanceReport(Dictionary<string,NumericMetric> Metrics,int Observations,string Policy);
public sealed record BenchmarkReturn(DateOnly Date,decimal Return);
public static class PortfolioAnalytics
{
    public static PerformanceReport Calculate(PortfolioResult portfolio,BenchmarkReturn[] benchmark,decimal initialCapital,decimal annualRiskFree=0,int sessionsPerYear=252)
    {
        if(initialCapital<=0||sessionsPerYear<=0||annualRiskFree<=-1||benchmark.GroupBy(x=>x.Date).Any(g=>g.Count()>1))throw new ArgumentException("INVALID_ANALYTICS_POLICY");
        var metrics=new Dictionary<string,NumericMetric>();
        void Put(string name,decimal? value,string reason="INSUFFICIENT_SAMPLES_OR_ZERO_DENOMINATOR")=>metrics[name]=new(value,value is null?reason:null);
        decimal? Ratio(decimal? x,decimal? y)=>x.HasValue&&y is not null and not 0?x/y:null;
        var daily=portfolio.Equity.Where(x=>x.DailyReturn.HasValue).ToArray();var returns=daily.Select(x=>x.DailyReturn!.Value).ToArray();
        var rf=(decimal)(Math.Pow(1+(double)annualRiskFree,1d/sessionsPerYear)-1);
        var excess=returns.Select(x=>x-rf).ToArray();var sd=ResearchMath.StdDev(excess);
        var root=(decimal)Math.Sqrt(sessionsPerYear);var mean=ResearchMath.Mean(excess);
        var complete=portfolio.Equity.Length>1&&daily.Length==portfolio.Equity.Length;
        Put("TotalReturn",portfolio.NetReturn);Put("GrossReturn",portfolio.GrossReturn);
        var end=portfolio.Equity.LastOrDefault()?.Equity;
        decimal? cagr=complete&&end>0?(decimal)(Math.Pow((double)(end.Value/initialCapital),(double)sessionsPerYear/portfolio.Equity.Length)-1):null;
        Put("CAGR",cagr);decimal? drawdown=portfolio.Equity.Any(x=>x.Drawdown.HasValue)?portfolio.Equity.Max(x=>x.Drawdown):null;
        Put("MaximumDrawdown",complete?drawdown:null,"INCOMPLETE_VALUATION");
        Put("SharpeRatio",complete&&excess.Length>1?Ratio(mean,sd)*root:null);
        decimal? downside=excess.Length>0?(decimal)Math.Sqrt((double)excess.Sum(x=>Math.Min(0,x)*Math.Min(0,x))/excess.Length):null;
        Put("SortinoRatio",complete&&excess.Length>1?Ratio(mean,downside)*root:null);Put("CalmarRatio",Ratio(cagr,drawdown));
        var exits=portfolio.Trades.Where(t=>t.Side=="SELL"&&t.FilledShares>0).ToArray();
        Put("WinRate",exits.Length>0?(decimal)exits.Count(t=>t.RealizedPnL>0)/exits.Length:null);
        var profit=exits.Sum(t=>Math.Max(0,t.RealizedPnL));var loss=-exits.Sum(t=>Math.Min(0,t.RealizedPnL));
        Put("ProfitFactor",Ratio(profit,loss));Put("Expectancy",ResearchMath.Mean(exits.Select(t=>t.RealizedPnL)));
        Put("Turnover",portfolio.Turnover);Put("TotalCommission",portfolio.Commission);Put("TotalTax",portfolio.Tax);Put("TotalSlippage",portfolio.Slippage);
        var lookup=benchmark.ToDictionary(x=>x.Date,x=>x.Return);var paired=daily.Where(x=>lookup.ContainsKey(x.Date)).ToArray();
        if(paired.Length==daily.Length&&complete&&paired.Length>1) {
            var x=paired.Select(p=>lookup[p.Date]).ToArray();var y=paired.Select(p=>p.DailyReturn!.Value).ToArray();
            decimal xm=x.Average(),ym=y.Average(),variance=x.Sum(v=>(v-xm)*(v-xm))/x.Length;
            var beta=variance==0?(decimal?)null:x.Select((v,i)=>(v-xm)*(y[i]-ym)).Average()/variance;
            Put("Beta",beta);Put("Alpha",beta.HasValue?((ym-rf)-beta*(xm-rf))*sessionsPerYear:null);
            var active=x.Select((v,i)=>y[i]-v).ToArray();Put("InformationRatio",Ratio(ResearchMath.Mean(active),ResearchMath.StdDev(active))*root);
        } else foreach(var name in new[]{"Beta","Alpha","InformationRatio"})Put(name,null,"BENCHMARK_PERIOD_MISMATCH_OR_INCOMPLETE_VALUATION");
        return new(metrics,returns.Length,"Daily simple returns; 252 sessions/year default; population SD; downside RMS over all sessions; annual arithmetic alpha; partial sell fills are trade observations; gross is net plus explicit cost addback on identical fills, not a separate frictionless simulation");
    }
}

public sealed record ModelQuality(string Id,Dictionary<string,bool> HardGates,Dictionary<string,NumericMetric> Metrics,decimal? Score,string[] Reasons);
public static class MultiObjectiveEvaluation
{
    public static readonly string[] RequiredGates=["ProviderRights","DatasetEligibility","PitIntegrity","ComponentCompleteness","SampleSufficiency","PartitionIsolation","ExecutionCostIntegrity","ReplayIntegrity"];
    public static ModelQuality Evaluate(string id,Dictionary<string,bool> gates,Dictionary<string,NumericMetric> metrics)
    {
        var reasons=RequiredGates.Where(g=>!gates.GetValueOrDefault(g)).Select(g=>"HARD_GATE_"+g).ToList();
        // Preregistered research utility, all bounds fixed before development; never fit from OOS.
        (string Key,decimal Weight,decimal Low,decimal High,bool Reverse)[] policy=[("RankIC",25,-1,1,false),("TotalReturn",20,-.5m,.5m,false),
            ("MaximumDrawdown",20,0,.5m,true),("Stability",15,0,1,false),("Coverage",10,0,1,false),("Turnover",10,0,20,true)];
        decimal total=0;
        foreach(var p in policy){var value=metrics.GetValueOrDefault(p.Key)?.Value;
            if(value is null){reasons.Add("MISSING_"+p.Key);continue;}
            var score=Math.Clamp((value.Value-p.Low)/(p.High-p.Low),0,1);total+=p.Weight*(p.Reverse?1-score:score);}
        return new(id,gates,metrics,reasons.Count==0?total:null,reasons.ToArray());
    }
    public static string[] Pareto(ModelQuality[] candidates)
    {
        var keys=new[]{"TotalReturn","MaximumDrawdown","Coverage","Turnover"};
        var eligible=candidates.Where(c=>RequiredGates.All(g=>c.HardGates.GetValueOrDefault(g))&&keys.All(k=>c.Metrics.GetValueOrDefault(k)?.Value is not null)).ToArray();
        decimal Value(ModelQuality c,string k)=>c.Metrics[k].Value!.Value*(k is "MaximumDrawdown" or "Turnover"?-1:1);
        return eligible.Where(c=>!eligible.Any(other=>other.Id!=c.Id&&keys.All(k=>Value(other,k)>=Value(c,k))&&keys.Any(k=>Value(other,k)>Value(c,k))))
            .Select(c=>c.Id).Order(StringComparer.Ordinal).ToArray();
    }
}

public sealed record MarketRegime(string Trend,string Volatility,int Samples,string Version,string? Reason);
public static class MarketRegimeClassifier
{
    public static MarketRegime Classify(DateOnly decision,BenchmarkReturn[] history,int lookback=60,decimal trendBoundary=.03m,decimal volatilityBoundary=.015m)
    {
        if(lookback<2||trendBoundary<0||volatilityBoundary<=0||history.GroupBy(x=>x.Date).Any(g=>g.Count()>1))throw new ArgumentException("INVALID_REGIME_POLICY");
        var values=history.Where(x=>x.Date<=decision).OrderByDescending(x=>x.Date).Take(lookback).OrderBy(x=>x.Date).Select(x=>x.Return).ToArray();
        if(values.Length<lookback)return new("Unknown","Unknown",values.Length,"HistoricalBenchmarkFixed-v1","INSUFFICIENT_LOOKBACK");
        decimal growth=values.Aggregate(1m,(v,r)=>v*(1+r))-1;var sd=ResearchMath.StdDev(values);
        return new(growth>trendBoundary?"Bull":growth< -trendBoundary?"Bear":"Sideways",sd>=volatilityBoundary?"HighVolatility":"LowVolatility",values.Length,"HistoricalBenchmarkFixed-v1",null);
    }
}
