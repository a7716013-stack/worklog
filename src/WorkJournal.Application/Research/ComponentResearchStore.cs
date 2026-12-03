using System.Text.Json;
using System.Security.Cryptography;
using WorkJournal.Domain.Research;
using WorkJournal.Application.Scoring;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
using WorkJournal.Web.Services.HistoricalResearch;
namespace WorkJournal.Application.Research;

// Reuses ComponentDatasetStore.Current and existing rights policies; no new approval path.
public sealed class ComponentResearchAuthorization(ComponentDatasetStore store,Func<CurrentResearchRights> rights,TimeProvider clock)
{
    public void Require(ComponentResearchRequest request)
    {
        if(request.EvidenceClass!="RealApproved"||request.Source.Snapshots.Any(s=>s.Evidence.Synthetic))throw new InvalidDataException("REAL_EVIDENCE_REQUIRED");
        var archives=request.ApprovalIds.Select(id=>store.Current(Guid.Parse(id))).ToArray();
        if(!archives.Select(a=>a.Receipt.Component.ToString()).Order().SequenceEqual(request.Plan.Components.Order()))throw new InvalidDataException("EXACT_COMPONENT_APPROVALS_REQUIRED");
        foreach(var a in archives) {
            var input=a.Input.Closure.Dataset.Source.Dataset;
            if(input.Archives.IsEmpty||input.Archives.Any(x=>x.Synthetic))throw new InvalidDataException("REAL_ARCHIVE_REQUIRED");
            ApprovedDatasetAdapter.RequireRights(input,rights(),clock.GetUtcNow());
            RealBaselineStore.ValidateLabels(a.Input.Closure.Dataset,request.Source);
            var rebuilt=new HistoricalDatasetBuilder().Build(input);
            if(rebuilt.DatasetSnapshotId!=a.Receipt.DatasetSnapshotId||rebuilt.DatasetChecksum!=a.Receipt.DatasetDigest||
                request.Source.CandidateVersion!=a.Receipt.CandidateVersion||request.Source.CreatedAt<a.Receipt.ApprovedAt)throw new InvalidDataException("APPROVAL_BUILD_IDENTITY_MISMATCH");
            foreach(var s in request.Source.Snapshots) {
                var expected=rebuilt.Snapshots.SingleOrDefault(x=>x.Data.Identity==s.Data.Identity);
                if(expected is null||ResearchMath.Digest(expected)!=ResearchMath.Digest(s)||s.Data.Identity.ParameterSetId!=a.Receipt.ParameterSetId||
                    s.Data.Identity.ParameterChecksum!=V3CandidateCalculator.ParameterChecksum(request.Source.Parameters))throw new InvalidDataException("APPROVED_SNAPSHOT_IDENTITY_MISMATCH");
            }
        }
    }
}
public sealed class ComponentResearchStore(string root)
{
    private static readonly Dictionary<string,(string Fingerprint,ComponentResearchRequest Input,ComponentResearchReport Report)> Cache=new();
    private static string FileDigest(string file){using var stream=File.OpenRead(file);return Convert.ToHexString(SHA256.HashData(stream));}
    private string Folder(Guid id)=>Path.Combine(Path.GetFullPath(root),id.ToString("N"));
    public ComponentResearchReport Execute(ComponentResearchRequest input,ComponentResearchAuthorization? authorization=null)
    {
        input=input with{Source=ResearchEngine.CanonicalRequest(input.Source)};
        Require(input,authorization);
        var final=Folder(input.RunId);Directory.CreateDirectory(Path.GetFullPath(root));
        if(Directory.Exists(final))throw new IOException("IMMUTABLE_RUN_EXISTS");
        var pending=Path.Combine(Path.GetFullPath(root),".pending-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
        HistoricalDatasetStore.WriteNew(Path.Combine(pending,"request.json"),input);
        try {
            var report=new ComponentResearchEngine().Run(input);
            Require(input,authorization); // current rights checked again before publishing any real result
            HistoricalDatasetStore.WriteNew(Path.Combine(pending,"report.json"),report);
            HistoricalDatasetStore.WriteNew(Path.Combine(pending,"manifest.json"),new[]{"request.json","report.json"}.ToDictionary(f=>f,f=>FileDigest(Path.Combine(pending,f))));
            Directory.Move(pending,final);return report;
        } catch(Exception e) {
            HistoricalDatasetStore.WriteNew(Path.Combine(pending,"failure.json"),new{input.RunId,Status="FAILED",Error=e.GetType().Name,Reason=e.Message});throw;
        }
    }
    private static void Require(ComponentResearchRequest r,ComponentResearchAuthorization? a) {
        if(r.EvidenceClass=="RealApproved"||r.Source.Snapshots.Any(s=>!s.Evidence.Synthetic)) {
            if(a is null)throw new InvalidOperationException("CURRENT_COMPONENT_APPROVAL_AND_RIGHTS_REQUIRED");a.Require(r);
        } else if(r.EvidenceClass!="Synthetic"||r.ApprovalIds.Length!=0)throw new InvalidDataException("SYNTHETIC_CANNOT_CLAIM_APPROVAL");
    }
    public (ComponentResearchRequest Input,ComponentResearchReport Report) Read(Guid id) {
        var dir=Folder(id);var manifest=HistoricalDatasetStore.Read<Dictionary<string,string>>(Path.Combine(dir,"manifest.json"));
        if(manifest.Count!=2||new[]{"request.json","report.json"}.Any(f=>!manifest.TryGetValue(f,out var digest)||digest!=FileDigest(Path.Combine(dir,f))))throw new InvalidDataException("RESEARCH_MANIFEST_MISMATCH");
        var fingerprint=manifest["request.json"]+manifest["report.json"];
        lock(Cache)if(Cache.TryGetValue(dir,out var saved)&&saved.Fingerprint==fingerprint)return(saved.Input,saved.Report);
        var input=HistoricalDatasetStore.Read<ComponentResearchRequest>(Path.Combine(dir,"request.json"));
        var report=HistoricalDatasetStore.Read<ComponentResearchReport>(Path.Combine(dir,"report.json"));
        if(input.RunId!=id||report.RunId!=id||report.InputDigest!=ResearchMath.Digest(input)||report.OutputDigest!=ResearchMath.Digest(report with{OutputDigest=""})||
            input.EvidenceClass!=report.EvidenceClass)throw new InvalidDataException("RESEARCH_IDENTITY_MISMATCH");
        lock(Cache){if(Cache.Count>=4)Cache.Clear();Cache[dir]=(fingerprint,input,report);}
        return(input,report);
    }
    public ComponentResearchReport Replay(Guid id,ComponentResearchAuthorization? authorization=null) {
        var saved=Read(id);Require(saved.Input,authorization);var result=new ComponentResearchEngine().Run(saved.Input);
        if(result.OutputDigest!=saved.Report.OutputDigest)throw new InvalidDataException("RESEARCH_REPLAY_MISMATCH");return result;
    }
}
