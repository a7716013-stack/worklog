using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record ModelComparisonSummary(string WeightSetId,int Folds,int RequiredFolds,decimal? MeanQuality,decimal? QualityStandardDeviation,
    decimal? MeanReturn,decimal? WorstDrawdown,decimal? MeanRankIc,decimal? Coverage,decimal? Turnover,string Status);
public sealed record ThresholdResearchResult(string Fold,string WeightSetId,string Policy,int Selected,int Eligible,decimal? SelectionRatio,
    ModelPredictiveMetrics Predictive,decimal? MeanOutcome,decimal? NetReturn,decimal? Drawdown,decimal Turnover,string PolicyDigest);
public sealed record RegimeResearchResult(string Fold,string WeightSetId,string Trend,string Volatility,int SampleCount,decimal Coverage,decimal? Ic,decimal? RankIc,
    decimal? ConditionalCompoundedReturn,decimal? MaximumPortfolioDrawdown,decimal? ConditionalSharpe,decimal Turnover,decimal? Stability,string Interpretation);
public static class ModelResearchAnalysis
{
    public static ModelComparisonSummary[] Compare(ModelResearchReport report)=>report.Folds.SelectMany(f=>f.Candidates).GroupBy(c=>c.Weights.Id).Select(g=>{
        var a=g.ToArray();bool complete=a.Length==report.Folds.Length&&a.All(c=>c.Quality.Score.HasValue);
        return new ModelComparisonSummary(g.Key,a.Length,report.Folds.Length,complete?ResearchMath.Mean(a.Select(c=>c.Quality.Score!.Value)):null,
            complete?ResearchMath.StdDev(a.Select(c=>c.Quality.Score!.Value)):null,ResearchMath.Mean(a.Where(c=>c.Backtest.NetReturn.HasValue).Select(c=>c.Backtest.NetReturn!.Value)),
            a.Max(c=>c.Performance.Metrics["MaximumDrawdown"].Value),ResearchMath.Mean(a.Where(c=>c.Predictive.RankIc.HasValue).Select(c=>c.Predictive.RankIc!.Value)),
            a.Min(c=>c.Predictive.Coverage),a.Average(c=>c.Backtest.Turnover),complete?"COMPARABLE_ALL_FOLDS":"INSUFFICIENT_FOLD_COVERAGE");
    }).OrderByDescending(x=>x.MeanQuality).ThenBy(x=>x.WeightSetId,StringComparer.Ordinal).ToArray();

    public static ThresholdResearchResult[] Thresholds(ModelResearchInput input,ModelResearchReport report)
    {
        var result=new List<ThresholdResearchResult>();
        foreach(var fold in report.Folds) {
            var candidate=fold.Candidates.FirstOrDefault(c=>c.Weights.Id==fold.SelectedByInnerTrain);if(candidate is null)continue;
            var rows=ModelComponentCalibration.Transform(ModelWalkForward.Rows(input.Observations,fold.Fold.Validation),fold.FinalParameters);
            var signals=rows.Select(r=>new ModelSignal(r.Date,r.Instrument,candidate.Weights.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray();
            var policies=new List<PortfolioPolicy>();
            policies.AddRange(new[]{50,55,60,65,70,75,80}.Select(t=>input.Strategy with{Version="Fixed-"+t,Strategy="SCORE_THRESHOLD",Threshold=t}));
            policies.AddRange(new[]{.05m,.10m,.20m}.Select(p=>input.Strategy with{Version="Percentile-"+p.ToString(System.Globalization.CultureInfo.InvariantCulture),Strategy="SCORE_THRESHOLD",TopPercentile=p,Threshold=0}));
            policies.AddRange(new[]{5,10,20}.Select(n=>input.Strategy with{Version="TopN-"+n,Strategy="SCORE_TOP_N",TopN=n}));
            policies.Add(input.Strategy with{Version="Hybrid-Top10-70",Strategy="SCORE_THRESHOLD",TopN=10,Threshold=70});
            policies.Add(input.Strategy with{Version="RiskFilter-50",Strategy="SCORE_THRESHOLD",MinimumRiskQuality=.5m,Threshold=70});
            foreach(var policy in policies) {
                var selected=signals.GroupBy(s=>s.Date).SelectMany(g=>{
                    var ordered=g.Where(s=>s.Score.HasValue&&(!policy.MinimumRiskQuality.HasValue||s.RiskQuality>=policy.MinimumRiskQuality)).OrderByDescending(s=>s.Score).ThenBy(s=>s.Instrument,StringComparer.Ordinal).ToArray();
                    if(policy.TopPercentile.HasValue&&ordered.Length>0){int n=Math.Max(1,(int)decimal.Ceiling(ordered.Length*policy.TopPercentile.Value));var cutoff=ordered[n-1].Score;
                        ordered=ordered.Where(s=>s.Score>=cutoff).ToArray();}
                    if(policy.Strategy=="SCORE_THRESHOLD")ordered=ordered.Where(s=>s.Score>=policy.Threshold).ToArray();return ordered.Take(policy.TopN);
                }).Select(s=>(s.Date,s.Instrument)).ToHashSet();
                var selectedRows=rows.Where(r=>selected.Contains((r.Date,r.Instrument))).ToArray();
                var portfolio=ResearchPortfolio.Run(policy,input.Costs,input.Sessions.Where(d=>d>=fold.Fold.Validation.Start&&d<=fold.Fold.Validation.End).ToArray(),
                    input.Bars.Where(b=>b.Date>=fold.Fold.Validation.Start&&b.Date<=fold.Fold.Validation.End).ToArray(),signals);
                result.Add(new(fold.Fold.Id,candidate.Weights.Id,policy.Version,selected.Count,rows.Length,rows.Length==0?null:(decimal)selected.Count/rows.Length,
                    ModelWalkForward.Predict(selectedRows,candidate.Weights,input.Protocol),ResearchMath.Mean(selectedRows.Where(r=>r.Outcome.HasValue).Select(r=>r.Outcome!.Value)),
                    portfolio.NetReturn,portfolio.Equity.Max(e=>e.Drawdown),portfolio.Turnover,portfolio.PolicyDigest));
            }
        }
        return result.ToArray();
    }
    public static RegimeResearchResult[] Regimes(ModelResearchInput input,ModelResearchReport report)
    {
        var result=new List<RegimeResearchResult>();
        foreach(var fold in report.Folds) {
            var candidate=fold.Candidates.FirstOrDefault(c=>c.Weights.Id==fold.SelectedByInnerTrain);if(candidate is null)continue;
            var groups=candidate.Backtest.Equity.GroupBy(e=>{var r=MarketRegimeClassifier.Classify(e.Date,input.Benchmark);return(r.Trend,r.Volatility);});
            foreach(var g in groups) {
                var dates=g.Select(e=>e.Date).ToHashSet();var rows=ModelComponentCalibration.Transform(ModelWalkForward.Rows(input.Observations,fold.Fold.Validation),fold.FinalParameters).Where(r=>dates.Contains(r.Date)).ToArray();
                var predictive=ModelWalkForward.Predict(rows,candidate.Weights,input.Protocol);var returns=g.Where(e=>e.DailyReturn.HasValue).Select(e=>e.DailyReturn!.Value).ToArray();
                var sd=ResearchMath.StdDev(returns);decimal? growth=returns.Length==g.Count()?returns.Aggregate(1m,(v,r)=>v*(1+r))-1:null;
                var turnover=candidate.Backtest.Trades.Where(t=>dates.Contains(t.Date)&&t.FilledShares>0).Sum(t=>t.FilledShares*t.Price!.Value)/input.Strategy.InitialCapital;
                result.Add(new(fold.Fold.Id,candidate.Weights.Id,g.Key.Trend,g.Key.Volatility,rows.Length,predictive.Coverage,predictive.Ic,predictive.RankIc,
                    growth,g.Max(e=>e.Drawdown),sd>0&&returns.Length>1?ResearchMath.Mean(returns)/sd*(decimal)Math.Sqrt(252):null,turnover,predictive.Stability,
                    "Conditional observed portfolio days; holdings may cross regimes; not a dynamically switched investable strategy"));
            }
        }
        return result.ToArray();
    }
}
