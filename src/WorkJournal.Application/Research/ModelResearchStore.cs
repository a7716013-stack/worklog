using System.Security.Cryptography;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public sealed class ModelResearchStore(string root)
{
    private static readonly Dictionary<string,(string Fingerprint,ModelResearchInput Input,ModelResearchReport Report)> Cache=new();
    private string Folder(Guid id)=>Path.Combine(Path.GetFullPath(root),id.ToString("N"));
    private static string Hash(string file){using var stream=File.OpenRead(file);return Convert.ToHexString(SHA256.HashData(stream));}
    public ModelResearchReport Execute(ModelResearchInput input,ModelResearchAuthorization? authorization=null,CancellationToken cancellationToken=default)
    {
        Require(input,authorization);var final=Folder(input.RunId);Directory.CreateDirectory(Path.GetFullPath(root));
        if(Directory.Exists(final))throw new IOException("IMMUTABLE_RUN_EXISTS");
        var pending=Path.Combine(Path.GetFullPath(root),".pending-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
        HistoricalDatasetStore.WriteNew(Path.Combine(pending,"request.json"),input);
        try {
            var report=ModelWalkForward.Run(input,input.EvidenceClass=="RealApproved",cancellationToken);Require(input,authorization);
            HistoricalDatasetStore.WriteNew(Path.Combine(pending,"report.json"),report);
            HistoricalDatasetStore.WriteNew(Path.Combine(pending,"manifest.json"),new[]{"request.json","report.json"}.ToDictionary(f=>f,f=>Hash(Path.Combine(pending,f))));
            Directory.Move(pending,final);return report;
        }catch(Exception e){HistoricalDatasetStore.WriteNew(Path.Combine(pending,"failure.json"),new{Status="FAILED",Reason=e.GetType().Name});throw;}
    }
    public (ModelResearchInput Input,ModelResearchReport Report) Read(Guid id)
    {
        var dir=Folder(id);var manifest=HistoricalDatasetStore.Read<Dictionary<string,string>>(Path.Combine(dir,"manifest.json"));
        if(manifest.Count!=2||new[]{"request.json","report.json"}.Any(f=>!manifest.TryGetValue(f,out var digest)||digest!=Hash(Path.Combine(dir,f))))throw new InvalidDataException("MODEL_MANIFEST_MISMATCH");
        var fingerprint=manifest["request.json"]+manifest["report.json"];
        lock(Cache)if(Cache.TryGetValue(dir,out var cached)&&cached.Fingerprint==fingerprint)return(cached.Input,cached.Report);
        var input=HistoricalDatasetStore.Read<ModelResearchInput>(Path.Combine(dir,"request.json"));var report=HistoricalDatasetStore.Read<ModelResearchReport>(Path.Combine(dir,"report.json"));
        if(input.RunId!=id||report.RunId!=id||input.EvidenceClass!=report.EvidenceClass||report.InputDigest!=ResearchMath.Digest(input)||
            report.OutputDigest!=ResearchMath.Digest(report with{OutputDigest=""}))throw new InvalidDataException("MODEL_IDENTITY_MISMATCH");
        lock(Cache){if(Cache.Count>=4)Cache.Clear();Cache[dir]=(fingerprint,input,report);}return(input,report);
    }
    public ModelResearchReport Replay(Guid id,ModelResearchAuthorization? authorization=null,CancellationToken cancellationToken=default)
    {
        var saved=Read(id);Require(saved.Input,authorization);var actual=ModelWalkForward.Run(saved.Input,saved.Input.EvidenceClass=="RealApproved",cancellationToken);
        if(actual.OutputDigest!=saved.Report.OutputDigest)throw new InvalidDataException("MODEL_REPLAY_MISMATCH");return actual;
    }
    internal static void Require(ModelResearchInput input,ModelResearchAuthorization? authorization)
    {
        if(input.EvidenceClass=="RealApproved") {
            if(authorization is null)throw new InvalidOperationException("CURRENT_REAL_RESEARCH_AUTHORIZATION_REQUIRED");authorization.Require(input);
        } else if(input.EvidenceClass!="Synthetic"||input.ApprovalIds.Length!=0)throw new InvalidDataException("INVALID_SYNTHETIC_IDENTITY");
    }
}

public static class CalibrationDiagnostics
{
    public static CalibrationDiagnosticRecord[] Read(ComponentResearchReport report)
    {
        if(report.OutputDigest!=ResearchMath.Digest(report with{OutputDigest=""}))throw new InvalidDataException("COMPONENT_REPORT_DIGEST_MISMATCH");
        return report.Attempts.SelectMany(a=>a.Calibrations.Where(c=>c.Parameters.Status=="BLOCKED").Select(c=>
            new CalibrationDiagnosticRecord(c.FeatureCode,a.Fold,c.Parameters.Policy.Method,c.SampleCount,c.Parameters.Population.Distinct().Count(),c.Parameters.BlockingReasons,c.InputDigest))).ToArray();
    }
}
