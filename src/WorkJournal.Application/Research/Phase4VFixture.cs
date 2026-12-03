using System.Collections.Immutable;
using WorkJournal.Application.Scoring;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Services.Evidence;
namespace WorkJournal.Application.Research;
public static class Phase4VFixture
{
    public static ComponentResearchRequest Create(string sha,string workingTreeDigest)
    {
        var f=Phase4USyntheticFixture.Create();var dates=f.Research.Outcomes.Sessions;
        var source=f.Research with{ResearchRunId=ComponentResearchEngine.Id("phase4v-source"),Protocol=f.Research.Protocol with{
            Version="phase4v-synthetic-3day-v1",Folds=[new("F1",new(dates[130],dates[153]),new(dates[157],dates[180]),new(dates[190],dates[192])),
                new("F2",new(dates[132],dates[155]),new(dates[159],dates[182]),new(dates[196],dates[200]))]}};
        var registered=Phase4USyntheticFixture.At(dates[129]);
        var hypothesis=new CandidateHypothesis("4v-train-normalization-v1","All","Fixed example bounds need train-only numeric fitting",
            "Phase4U synthetic engineering fixture, not predictive evidence","Fit normalization on each fold Train; preserve raw formulas and total weights",
            "Measure saturation and stability across preregistered alternatives","Overfit, changing interpretation, limited synthetic horizon",
            "Two synthetic development folds; independent OOS excluded",registered.AddSeconds(-1),true);
        var variants=NumericalCalibration.Methods.Select((m,i)=>new ResearchVariant("method-"+i,new(m))).ToList();
        variants.Add(new("lookback-10",new("Linear"),Lookback:10));
        variants.Add(new("risk-10",new("Linear"),RiskHorizon:10));
        variants.Add(new("institutional-10",new("Linear"),InstitutionalHorizon:10));
        variants.Add(new("bounds-10-90",new("WinsorizedPercentile",.1m,.9m)));
        variants.Add(new("hump-peak-40",new("Peak/Hump",PeakQuantile:.4m)));
        variants.AddRange(CandidateFeatureCatalog.Create(Guid.Empty).Select(f=>new ResearchVariant("ablation-"+f.Code,new("Linear"),OmitFeature:f.Code)));
        var plan=new ComponentResearchPlan("ComponentResearch-v1",registered,120,10,20,200,64,
            "Coverage, IC, RankIC, daily stability, saturation, complexity and risk diagnostics; no single-peak winner; independent review required",
            ["Trend","Momentum","VolumePrice","Institutional","RelativeStrength","RiskQuality"],variants.ToArray(),hypothesis);
        return new(ComponentResearchEngine.Id("phase4v-synthetic-run"),source.CreatedAt,sha,workingTreeDigest,"Synthetic",[],source,plan);
    }
}
