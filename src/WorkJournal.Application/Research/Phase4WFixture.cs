using System.Collections.Immutable;
using WorkJournal.Application.Scoring;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Models.V2;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public static class Phase4WFixture
{
    public const string Version="Phase4W-Synthetic-OhlcvFlow-960x12-v1";
    public static ModelResearchInput Create(string sha,string tree,CancellationToken cancellationToken=default)
    {
        var parameters=Phase4USyntheticFixture.Create().Research.Parameters;
        var checksum=V3CandidateCalculator.ParameterChecksum(parameters);var start=new DateOnly(2018,1,1);
        var dates=Enumerable.Range(0,1500).Select(start.AddDays).Where(d=>d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).Take(960).ToArray();
        var ids=Enumerable.Range(1,12).Select(i=>ComponentResearchEngine.Id(Version+"/"+i)).ToImmutableArray();
        DateTimeOffset At(DateOnly d)=>new(d.ToDateTime(new TimeOnly(18,0)),TimeSpan.Zero);
        decimal Close(int day,int stock)=>100+stock*3+day*.015m+(decimal)Math.Sin(day/(8d+stock)+stock)*8+(decimal)Math.Cos(day/37d+stock)*5;
        var bars=new List<ResearchBar>();var series=new List<CandidateSeries>();
        for(int k=0;k<ids.Length;k++) {
            var cb=new List<CandidateBar>();var flows=new List<CandidateFlow>();
            for(int d=0;d<dates.Length;d++) {
                var close=Close(d,k);long volume=1000000+(d*137+k*7919)%500000;
                decimal open=d==0?close:Close(d-1,k)*(1+(decimal)Math.Sin(d+k)*.002m);
                cb.Add(new(dates[d],close,Math.Max(open,close)+1,Math.Min(open,close)-1,volume,At(dates[d])));
                flows.Add(new(dates[d],(decimal)Math.Sin(d/(3d+k)+k)*20000,(decimal)Math.Cos(d/11d+k)*10000,(d%7-3)*1000,At(dates[d])));
                bars.Add(new(dates[d],ids[k].ToString(),open,close,volume,"Stock"));
            }
            series.Add(new(ids[k],cb.ToImmutableArray(),flows.ToImmutableArray()));
        }
        var benchmark=dates.Select((date,i)=>new CandidateBar(date,Close(i,13),Close(i,13)+1,Close(i,13)-1,10000000,At(date))).ToImmutableArray();
        var sourceDigest=ResearchMath.Digest(new{Version,parameters,Series=series,Bars=bars,Benchmark=benchmark});
        var observations=new List<ModelObservation>();var calculator=new V3CandidateCalculator();
        var keys=new[]{"Trend","Momentum","VolumePrice","Institutional","RelativeStrength","RiskQuality"};
        for(int d=250;d<dates.Length;d++) {
            cancellationToken.ThrowIfCancellationRequested();
            var date=dates[d];var slice=dates.Skip(d-249).Take(250).ToImmutableArray();
            var identity=new CandidateIdentity(ComponentResearchEngine.Id(sourceDigest+date),ComponentResearchEngine.Id(Version+"universe"+date),
                ComponentResearchEngine.Id(Version+"benchmark"),ComponentResearchEngine.Id(Version+"versions"),ComponentResearchEngine.Id(checksum),checksum,
                ResearchMath.Digest(new{sourceDigest,date}),ResearchMath.Digest(ids),ResearchMath.Digest(benchmark.Take(d+1)),"SyntheticRaw-v1",date,At(date));
            var input=new CandidateDataset(identity,FoundationStatus.Finalized,At(dates[0]),At(dates[0]),slice,ids,
                series.Select(s=>s with{Bars=s.Bars.Skip(d-249).Take(250).ToImmutableArray(),Flows=s.Flows.Skip(d-249).Take(250).ToImmutableArray()}).ToImmutableArray(),
                benchmark.Skip(d-249).Take(250).ToImmutableArray());
            for(int k=0;k<ids.Length;k++) {
                var trace=calculator.Calculate(input,ids[k],parameters);
                observations.Add(new(date,ids[k].ToString(),keys.Select(key=>trace.Components.Single(c=>c.Evidence.Code.ToString()==key).Evidence.Value).ToArray(),At(date),
                    d+20<dates.Length?Close(d+20,k)/Close(d,k)-1:null,d+20<dates.Length?dates[d+20]:null,null));
            }
        }
        var registered=At(dates[0]).AddDays(-1);var started=At(dates[750]);
        var hypothesis=new CandidateHypothesis("phase4w-weight-search-v1","FullModel","Component effects may require different research weights",
            "Synthetic numeric engineering; not predictive market evidence","Search constrained six-component weights with immutable v1 formulas",
            "Compare coverage, predictive metrics, costs and stability","Overfit and synthetic-only distribution","Four development folds; independent OOS excluded",registered.AddDays(-1),true);
        var searches=new[]{"FixedBaseline","PresetComparison","ConstrainedGridSearch","CoordinateSearch","SeededRandomSearch","LocalSensitivity"}
            .Select(m=>new WeightSearchRequest(m,new(),16,335,registered,started)).ToArray();
        return new(ComponentResearchEngine.Id(Version+sha+tree),sha,tree,"Synthetic",started,sourceDigest,FormulaCatalog.Identity.FormulaDigest,checksum,
            sourceDigest,[],ResearchMath.Digest(ids),ResearchMath.Digest(benchmark),hypothesis,new("WalkForward-252-63-20-v1",registered),searches,
            new("EqualWeight-v1","SCORE_REBALANCE"),new("AssumedStockCosts-v1",dates[0],dates[^1],"Stock"),dates,observations.ToArray(),bars.ToArray(),
            benchmark.Select((b,i)=>new BenchmarkReturn(b.Date,i==0?0:b.Close/benchmark[i-1].Close-1)).ToArray());
    }
}
