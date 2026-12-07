using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record ModelComponentParameter(string Component,ResearchPeriod Train,DateTimeOffset AsOf,int Samples,int UniqueValues,
    decimal? Lower,decimal? Upper,string MethodVersion,string Status,string[] Reasons,string Checksum);
public static class ModelComponentCalibration
{
    public const string Version="ResearchComponentTrainQuantileLinear-v1";
    public static readonly string[] Components=["Trend","Momentum","VolumePrice","Institutional","RelativeStrength","RiskQuality"];
    public static string FormulaDigest(string rawFormula)=>ResearchMath.Digest(new{Version,RawFormula=rawFormula,Quantiles=new[]{.05m,.95m},Aggregation="ConstrainedSixWeights/StrictComplete/NoRedistribution-v1"});
    public static ModelComponentParameter[] Fit(ModelObservation[] source,ResearchPeriod train,DateOnly firstValidation,ModelResearchProtocol policy)
    {
        if(train.Start>train.End||train.End>=firstValidation)throw new ArgumentException("TRAIN_PARAMETER_PARTITION_INVALID");
        var rows=source.Where(r=>r.Date>=train.Start&&r.Date<=train.End).ToArray();
        var asOf=new DateTimeOffset(train.End.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero);
        return Components.Select((component,index)=>{
            var eligible=rows.Where(r=>r.AvailableAt<=asOf&&r.Components[index] is >=0 and <=1).ToArray();
            var values=eligible.Select(r=>r.Components[index]!.Value).Order().ToArray();var unique=values.Distinct().Count();
            var lower=ResearchMath.Percentile(values,.05m);var upper=ResearchMath.Percentile(values,.95m);var reasons=new List<string>();
            if(values.Length<policy.MinimumPairs||eligible.Select(r=>r.Date).Distinct().Count()<policy.MinimumDates)reasons.Add("INSUFFICIENT_TRAIN_SAMPLES");
            if(unique<2)reasons.Add("CONSTANT_TRAIN_DISTRIBUTION");
            if(lower>=upper)reasons.Add("DEGENERATE_FITTED_BOUNDS");
            var p=new ModelComponentParameter(component,train,asOf,values.Length,unique,lower,upper,Version,reasons.Count==0?"FITTED":"BLOCKED",reasons.ToArray(),"");
            return p with{Checksum=ResearchMath.Digest(p)};
        }).ToArray();
    }
    public static ModelObservation[] Transform(ModelObservation[] rows,ModelComponentParameter[] parameters)
    {
        if(parameters.Length!=6||!parameters.Select(p=>p.Component).SequenceEqual(Components)||parameters.Any(p=>p.MethodVersion!=Version||p.Checksum!=ResearchMath.Digest(p with{Checksum=""})))
            throw new InvalidDataException("MODEL_PARAMETER_CHECKSUM_MISMATCH");
        return rows.Select(r=>r with{Components=parameters.Select((p,i)=>p.Status=="FITTED"&&r.Components[i] is {} raw
            ?(decimal?)CandidateMath.Linear(raw,new LinearBounds(p.Lower!.Value,p.Upper!.Value)):null).ToArray()}).ToArray();
    }
}
