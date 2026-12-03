using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record CalibrationPolicy(string Method, decimal LowerQuantile=.05m, decimal UpperQuantile=.95m,
    int MinimumSamples=30, bool Reverse=false, decimal PeakQuantile=.5m, string Version="TrainFit-v1");
public sealed record CalibrationSample(Guid InstrumentId, DateOnly Date, DateTimeOffset AvailableAt, decimal? RawValue, ResearchPartition Partition);
public sealed record CalibrationRequest(Guid CalibrationRunId,string FeatureCode,CalibrationPolicy Policy,ResearchPeriod TrainingWindow,
    DateTimeOffset AsOf,DateOnly FirstValidationDate,string UniverseSnapshotId,string DatasetApprovalId,string DatasetSnapshotId,
    string FormulaDigest,string CodeCommitSha,string EvidenceClass,CalibrationSample[] Samples);
public sealed record FittedParameterSet(string ParameterSetId,string Checksum,string MethodVersion,string FeatureCode,
    CalibrationPolicy Policy,decimal? Lower,decimal? Upper,decimal? Mean,decimal? StandardDeviation,decimal[] Population,Anchor[] Anchors,
    string Status,string[] BlockingReasons);
public sealed record CalibrationResult(Guid CalibrationRunId,string FeatureCode,ResearchPeriod TrainingWindow,DateTimeOffset AsOf,
    string UniverseSnapshotId,string DatasetApprovalId,string DatasetSnapshotId,string FormulaDigest,string CodeCommitSha,string EvidenceClass,
    int SampleCount,int ExcludedCount,string InputDigest,string OutputDigest,FittedParameterSet Parameters,CalibrationReceipt Receipt);
public sealed record NormalizationResult(decimal? Value,string? Reason);

// Frozen training distributions, distinct from Candidate-v1 cross-sectional percentiles.
public static class NumericalCalibration
{
    public static readonly string[] Methods=["Linear","InverseLinear","HistoricalPercentile","WinsorizedPercentile","Piecewise","Peak/Hump","ZScoreToCDF"];
    public static CalibrationResult Fit(CalibrationRequest request)
    {
        var p=request.Policy;
        if(DateOnly.FromDateTime(request.AsOf.UtcDateTime)>=request.FirstValidationDate)throw new ArgumentException("CALIBRATION_MUST_BE_FROZEN_BEFORE_VALIDATION");
        if(!Methods.Contains(p.Method)||p.Version!="TrainFit-v1"||p.LowerQuantile<0||p.UpperQuantile>1||p.LowerQuantile>=p.UpperQuantile||
            p.MinimumSamples<2||p.PeakQuantile<=p.LowerQuantile||p.PeakQuantile>=p.UpperQuantile)throw new ArgumentException("INVALID_CALIBRATION_POLICY");
        if(!CandidateFeatureCatalog.Create(Guid.Empty).Any(f=>f.Code==request.FeatureCode)||request.CalibrationRunId==Guid.Empty||
            request.CodeCommitSha.Length!=40||!request.CodeCommitSha.All(Uri.IsHexDigit)||
            new[]{request.FormulaDigest,request.DatasetSnapshotId,request.DatasetApprovalId,request.UniverseSnapshotId}.Any(string.IsNullOrWhiteSpace)||
            request.EvidenceClass is not ("Synthetic" or "RealApproved"))throw new ArgumentException("CALIBRATION_IDENTITY_REQUIRED");
        if(request.Samples.Any(s=>s.Partition==ResearchPartition.Train&&(s.Date<request.TrainingWindow.Start||s.Date>request.TrainingWindow.End)))
            throw new ArgumentException("TRAIN_WINDOW_MISMATCH");
        var train=request.Samples.Where(s=>s.Partition==ResearchPartition.Train).OrderBy(s=>s.Date).ThenBy(s=>s.InstrumentId).ToArray();
        if(train.GroupBy(s=>(s.Date,s.InstrumentId)).Any(g=>g.Count()!=1))throw new ArgumentException("DUPLICATE_CALIBRATION_SAMPLE");
        var valid=train.Where(s=>s.AvailableAt<=request.AsOf&&s.RawValue is >=-1000000000000m and <=1000000000000m).Select(s=>s.RawValue!.Value).Order().ToArray();
        var reasons=new List<string>();
        if(valid.Length<p.MinimumSamples)reasons.Add("INSUFFICIENT_TRAIN_SAMPLES");
        if(valid.Length>0&&valid[0]==valid[^1])reasons.Add("CONSTANT_TRAIN_DISTRIBUTION");
        var lower=ResearchMath.Percentile(valid,p.LowerQuantile);var upper=ResearchMath.Percentile(valid,p.UpperQuantile);
        if(lower.HasValue&&lower==upper&&!reasons.Contains("CONSTANT_TRAIN_DISTRIBUTION"))reasons.Add("DEGENERATE_FITTED_BOUNDS");
        var mean=ResearchMath.Mean(valid);var sd=ResearchMath.StdDev(valid);
        Anchor[] anchors=[];
        if(reasons.Count==0) {
            var q=p.Method=="Peak/Hump"?new[]{p.LowerQuantile,p.PeakQuantile,p.UpperQuantile}:new[]{p.LowerQuantile,.5m*(p.LowerQuantile+p.UpperQuantile),p.UpperQuantile};
            anchors=q.Select((v,i)=>new Anchor(ResearchMath.Percentile(valid,v)!.Value,p.Method=="Peak/Hump"?(i==1?1m:0m):i/2m)).ToArray();
            if(anchors.Zip(anchors.Skip(1)).Any(x=>x.First.X>=x.Second.X))reasons.Add("DEGENERATE_FITTED_ANCHORS");
        }
        // Validation and OOS do not enter the fitting identity or receipt.
        var input=ResearchMath.Digest(request with {Samples=train});
        var set=new FittedParameterSet("fit-"+input[..24],"","TrainFit-v1/LinearOrderStatistic/PopulationSD/ClampOutside/MidrankHistorical",request.FeatureCode,p,
            lower,upper,mean,sd,p.Method=="WinsorizedPercentile"&&lower.HasValue&&upper.HasValue?valid.Select(x=>Math.Clamp(x,lower.Value,upper.Value)).ToArray():valid,
            anchors,reasons.Count==0?"FITTED":"BLOCKED",reasons.ToArray());
        set=set with{Checksum=ResearchMath.Digest(set)};
        var receipt=CandidateGovernance.Calibrate(request.CalibrationRunId.ToString(),set.ParameterSetId,set.Checksum,request.TrainingWindow,request.AsOf,
            request.FirstValidationDate,p.Method,request.UniverseSnapshotId);
        var result=new CalibrationResult(request.CalibrationRunId,request.FeatureCode,request.TrainingWindow,request.AsOf,request.UniverseSnapshotId,request.DatasetApprovalId,
            request.DatasetSnapshotId,request.FormulaDigest,request.CodeCommitSha,request.EvidenceClass,valid.Length,train.Length-valid.Length,input,"",set,receipt);
        return result with{OutputDigest=ResearchMath.Digest(result)};
    }
    public static NormalizationResult Transform(FittedParameterSet p,decimal? raw)
    {
        if(p.Checksum!=ResearchMath.Digest(p with{Checksum=""}))throw new InvalidDataException("PARAMETER_CHECKSUM_MISMATCH");
        return TransformValidated(p,raw);
    }
    internal static NormalizationResult TransformValidated(FittedParameterSet p,decimal? raw)
    {
        if(p.Status!="FITTED")return new(null,string.Join(';',p.BlockingReasons));
        if(raw is null)return new(null,"MISSING_RAW_VALUE");
        if(raw is <-1000000000000m or >1000000000000m)return new(null,"RAW_MAGNITUDE_OUTSIDE_POLICY");
        var x=raw.Value;var bounds=new LinearBounds(p.Lower!.Value,p.Upper!.Value);
        var value=p.Policy.Method switch {
            "Linear"=>CandidateMath.Linear(x,bounds),"InverseLinear"=>CandidateMath.InverseLinear(x,bounds),
            "HistoricalPercentile"=>CandidateMath.Percentile(x,p.Population),
            "WinsorizedPercentile"=>CandidateMath.Percentile(Math.Clamp(x,bounds.Lower,bounds.Upper),p.Population),
            "Piecewise" or "Peak/Hump"=>CandidateMath.Piecewise(x,p.Anchors),
            "ZScoreToCDF"=>Cdf((x-p.Mean!.Value)/p.StandardDeviation!.Value),_=>throw new ArgumentException("UNKNOWN_METHOD")};
        return new(p.Policy.Reverse?1-value:value,null);
    }
    // Abramowitz-Stegun 7.1.26, clamped at +/-8; fixed coefficients/version, error < 1e-7.
    public static decimal Cdf(decimal z)
    {
        if(z<=-8)return 0;if(z>=8)return 1;
        double x=Math.Abs((double)z)/Math.Sqrt(2),t=1/(1+.3275911*x);
        double erf=1-(((((1.061405429*t-1.453152027)*t)+1.421413741)*t-.284496736)*t+.254829592)*t*Math.Exp(-x*x);
        return Math.Clamp(decimal.Round((decimal)(.5*(1+Math.Sign(z)*erf)),12),0,1);
    }
}
