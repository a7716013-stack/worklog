using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Research;
internal static class Scenario
{
    public static ModelResearchInput Create()
    {
        var dates=Enumerable.Range(0,960).Select(i=>new DateOnly(2018,1,1).AddDays(i)).ToArray();
        var now=new DateTimeOffset(2017,1,1,0,0,0,TimeSpan.Zero);var started=new DateTimeOffset(2020,1,1,0,0,0,TimeSpan.Zero);
        var rows=new List<ModelObservation>();var bars=new List<ResearchBar>();
        for(int d=0;d<dates.Length;d++)for(int k=0;k<12;k++) {
            decimal Price(int day)=>100+k+day*.01m+(decimal)Math.Sin(day/11d+k)*5;
            var at=new DateTimeOffset(dates[d].ToDateTime(new TimeOnly(18,0)),TimeSpan.Zero);
            var components=Enumerable.Range(0,6).Select(c=>(decimal?)(.5m+(decimal)Math.Sin(d/13d+k+c)*.4m)).ToArray();
            rows.Add(new(dates[d],k.ToString(),components,at,d+20<dates.Length?Price(d+20)/Price(d)-1:null,d+20<dates.Length?dates[d+20]:null,true));
            bars.Add(new(dates[d],k.ToString(),Price(Math.Max(0,d-1)),Price(d),1000000,"Stock"));
        }
        var hypothesis=new CandidateHypothesis("unit-hypothesis","All","Test","Synthetic unit inputs","Research weights","Test numerical path","No market validity","Development only",now.AddDays(-1),true);
        return new(Guid.NewGuid(),new string('a',40),ResearchMath.Digest("unit tree"),"Synthetic",started,ResearchMath.Digest("unit source"),FormulaCatalog.Identity.FormulaDigest,
            ResearchMath.Digest("unit parameters"),"synthetic-unit-dataset",[],"synthetic-unit-universe","synthetic-unit-benchmark",hypothesis,new("unit-protocol",now),
            [new("PresetComparison",new(),6,335,now,started)],new("unit-strategy","SCORE_REBALANCE"),new("unit-assumed-cost",dates[0],dates[^1],"Stock",LotSize:1),dates,
            rows.ToArray(),bars.ToArray(),dates.Select((d,i)=>new BenchmarkReturn(d,(decimal)Math.Sin(i/7d)*.001m)).ToArray());
    }
}
