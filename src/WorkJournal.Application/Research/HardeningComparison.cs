using WorkJournal.Domain.Research;
using WorkJournal.Web.Models;
using WorkJournal.Web.Services;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;
public sealed record ChampionComparison(string Model,string Mode,string FormulaIdentity,string UniverseDigest,string SignalDigest,int Observations,int Complete,
    decimal Coverage,int CommonEligible,NumericMetric RankIc,HardenedPortfolio Execution,PerformanceReport Performance,string EvidenceClass);
public static class HardeningComparison
{
    public static Dictionary<string,ModelSignal[]> Signals(ModelResearchInput input,ModelFoldResult fold,CancellationToken cancellationToken)
    {
        // Release replay intentionally assigns a new run ID; source identity, not run identity, binds the preserved raw fixture.
        if(input.EvidenceClass!="Synthetic"||input.SourceDigest!="F5137C23266597C3E78C4C19BB980D4A3064328AA11D998FA8C51F332BF1AC28"||input.DatasetSnapshotId!=input.SourceDigest)
            throw new InvalidOperationException("LEGACY_RAW_FIXTURE_SOURCE_NOT_VERIFIED");
        var baseline=WeightSet.Create([25,15,15,20,15,10],new());var research=WeightSet.Create([5,5,5,35,35,15],new());
        var raw=ModelWalkForward.Rows(input.Observations,fold.Fold.Validation);
        var transformed=ModelComponentCalibration.Transform(raw,fold.FinalParameters);
        var result=new Dictionary<string,ModelSignal[]>{
            ["Candidate-v1"]=raw.Select(r=>new ModelSignal(r.Date,r.Instrument,baseline.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray(),
            ["ResearchCandidate"]=transformed.Select(r=>new ModelSignal(r.Date,r.Instrument,research.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray()};
        var radar=new List<ModelSignal>();var swing=new List<ModelSignal>();var strategies=Enumerable.Range(0,7).Select(_=>new List<ModelSignal>()).ToArray();
        var ids=Enumerable.Range(1,12).Select(i=>ComponentResearchEngine.Id(Phase4WFixture.Version+"/"+i).ToString()).ToArray();
        for(int k=0;k<ids.Length;k++) {
            var bars=input.Bars.Where(b=>b.Instrument==ids[k]).OrderBy(b=>b.Date).ToArray();
            var history=bars.Select(b=>new SwingBar(b.Date,b.Open,Math.Max(b.Open!.Value,b.Close!.Value)+1,Math.Min(b.Open.Value,b.Close.Value)-1,b.Close,b.Volume)).ToArray();
            var flows=bars.Select((b,d)=>new SwingFlow(b.Date,(decimal)Math.Sin(d/(3d+k)+k)*20000,(decimal)Math.Cos(d/11d+k)*10000,(d%7-3)*1000)).ToArray();
            foreach(var row in raw.Where(r=>r.Instrument==ids[k])) {
                cancellationToken.ThrowIfCancellationRequested();int d=Array.FindIndex(bars,b=>b.Date==row.Date);var b=bars[d];
                var hs=history.Take(d+1).ToArray();var fs=flows.Take(d+1).ToArray();
                // Revenue/events are separately identified synthetic PIT inputs; they never enter production stock data.
                var events=new[]{new MarketEvent(ids[k],"Synthetic revenue announcement","營收",row.AvailableAt.AddDays(-1),"Synthetic","","Unknown","Engineering fixture")};
                var quote=new MarketQuote(new(ids[k],"Synthetic-"+k,"TWSE",false),b.Date,b.Close!.Value,d>0?b.Close-bars[d-1].Close:null,b.Volume);
                var score=MarketRadarScoreCalculator.Calculate(quote,new(hs,fs,10+k,row.Date.AddMonths(-1)),events);
                var s=SwingCalculator.Calculate(hs,fs);
                radar.Add(new(row.Date,ids[k],score.Score,null,null,row.AvailableAt));
                swing.Add(new(row.Date,ids[k],s.Score,null,null,row.AvailableAt));
                for(int j=0;j<7;j++)strategies[j].Add(new(row.Date,ids[k],s.Score,null,s.Strategies[j].Passed,row.AvailableAt));
            }
        }
        result["LegacyRadar"]=radar.ToArray();result["LegacySwing"]=swing.ToArray();
        for(int j=0;j<7;j++)result["LegacySwingStrategy"+(j+1)]=strategies[j].ToArray();return result;
    }
    public static ChampionComparison[] Run(ModelResearchInput input,ModelFoldResult fold,HardeningProtocol protocol,CorporateActionArchive actions,
        InstrumentSector[] sectors,Dictionary<string,ModelSignal[]> signals,CancellationToken cancellationToken)
    {
        var sessions=input.Sessions.Where(d=>d>=fold.Fold.Validation.Start&&d<=fold.Fold.Validation.End).ToArray();
        var raw=ModelWalkForward.Rows(input.Observations,fold.Fold.Validation).ToDictionary(r=>(r.Date,r.Instrument));
        var common=raw.Keys.Where(key=>signals.Values.All(s=>s.Any(v=>v.Date==key.Date&&v.Instrument==key.Instrument&&v.Score.HasValue))).ToHashSet();
        var universe=ResearchMath.Digest(common.OrderBy(k=>k.Date).ThenBy(k=>k.Instrument,StringComparer.Ordinal).Select(k=>new{k.Date,k.Instrument}).ToArray());var results=new List<ChampionComparison>();
        foreach(var model in signals)foreach(var mode in new[]{"ScoreOnlyCommonThreshold70","EndToEnd"}) {
            var eligible=model.Value.Where(s=>common.Contains((s.Date,s.Instrument))).ToArray();
            var pairs=eligible.Where(s=>raw[(s.Date,s.Instrument)].Outcome.HasValue).GroupBy(s=>s.Date).Select(g=>g.ToArray());
            var ic=ResearchMath.Mean(pairs.Where(a=>a.Length>=input.Protocol.MinimumCrossSection).Select(a=>ResearchMath.RankIc(a.Select(s=>s.Score!.Value).ToArray(),a.Select(s=>raw[(s.Date,s.Instrument)].Outcome!.Value).ToArray())).Where(x=>x.HasValue).Select(x=>x!.Value));
            var policy=input.Strategy with{Version="Comparison-v2/"+mode,Threshold=mode=="EndToEnd"&&model.Key.StartsWith("LegacySwing",StringComparison.Ordinal)?75:70,
                Strategy=mode=="EndToEnd"&&model.Key.StartsWith("LegacySwingStrategy",StringComparison.Ordinal)?"SCORE_SWING_FILTER":"SCORE_REBALANCE"};
            var execution=ResearchPortfolio.Run(policy,input.Costs,sessions,input.Bars,eligible,protocol,actions,sectors,cancellationToken);
            results.Add(new(model.Key,mode,model.Key.StartsWith("Legacy",StringComparison.Ordinal)?"UnchangedLegacyCalculator-v1":model.Key=="Candidate-v1"?input.FormulaDigest:"FrozenDevelopmentCalibration-5-5-5-35-35-15",
                universe,ResearchMath.Digest(model.Value),model.Value.Length,model.Value.Count(s=>s.Score.HasValue),(decimal)model.Value.Count(s=>s.Score.HasValue)/model.Value.Length,
                common.Count,new(ic,ic.HasValue?null:"INSUFFICIENT_PAIRS"),execution,PortfolioAnalytics.Calculate(execution.Portfolio,input.Benchmark,policy.InitialCapital),"Synthetic"));
        }
        return results.ToArray();
    }
}
