using System.Text.Json;
using WorkJournal.Application.Scoring;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public sealed record TrustedOperatorSettings(string Operator,string Environment,Dictionary<string,string> ReviewerPublicKeys,
    string[] ApprovedGrantDigests,string[] RevokedGrantIds,string ArchiveRoot,string ComponentStoreRoot,string RightsFile,string ComponentRequestFile,
    string EvidenceRoot,string AuthorityRoot,string ClosureRoot,string GlobalHoldoutRoot,string SealedRequestFile,string SealedInventoryFile,string OosComponentRequestFile);
public sealed record SealedHoldoutInventory(HoldoutScope Scope,HistoricalSourceRow[] Sources,IndependentResearchGrant SourceGrant);
public sealed record CurrentRightsResult(string Purpose,string Status,string[] Reasons,DateTimeOffset CheckedAt,string? EvidenceDigest);
public static class CurrentRealResearchReadiness
{
    public static CurrentRightsResult[] Evaluate(CurrentResearchRights? rights,DateTimeOffset now)
    {
        return new[]{"ACQUIRE","STORE","RESEARCH","REDISTRIBUTE"}.Select(purpose=> {
            var reasons=new List<string>();
            if(rights is null||!rights.Trust.Isolated||rights.Plans.Length==0||string.IsNullOrWhiteSpace(rights.RequestedBy))reasons.Add("CURRENT_TRUSTED_RIGHTS_UNAVAILABLE");
            else foreach(var plan in rights.Plans) {
                if(plan.Fixture||plan.Id!=ForwardCaptureStore.PlanId(plan)||!rights.Permissions.Any(p=>p.PlanId==plan.Id&&p.Purpose==purpose&&p.Status=="GRANTED"&&
                    p.ValidFrom<=now&&p.ExpiresAt>now&&p.RetentionDays>=plan.MinimumRetentionDays&&p.Digest==ResearchMath.Digest(p with{Digest=""})&&
                    !string.IsNullOrWhiteSpace(p.Reviewer)&&!string.Equals(p.Reviewer,rights.RequestedBy,StringComparison.OrdinalIgnoreCase)&&
                    rights.Trust.PermissionDigests.Contains(p.Digest)&&!rights.Trust.RevokedDigests.Contains(p.Digest)))reasons.Add("SOURCE_"+purpose+"_RIGHT_REQUIRED");
            }
            if(rights?.Pilot is {} pilot) {
                try{PilotScopeRules.Require(pilot,rights.PilotAuthorization??throw new InvalidOperationException(),rights.Trust,now,purpose);}
                catch(Exception e)when(e is InvalidOperationException or ArgumentException or InvalidDataException){reasons.Add("PILOT_NOT_CURRENTLY_AUTHORIZED");}
            }
            return new CurrentRightsResult(purpose,reasons.Count==0?"ELIGIBLE_FOR_OPERATOR_SCOPE_REVALIDATION":"BLOCKED",reasons.Distinct().ToArray(),now,rights is null?null:ResearchMath.Digest(rights));
        }).ToArray();
    }
}

// The settings path is provisioned by the administrator's host environment. It is deliberately not a CLI request argument.
public sealed class TrustedResearchOperator(string settingsPath,TimeProvider clock)
{
    private TrustedOperatorSettings Settings() {
        var value=JsonSerializer.Deserialize<TrustedOperatorSettings>(File.ReadAllText(settingsPath))??throw new InvalidDataException("TRUSTED_OPERATOR_CONFIG_INVALID");
        if(!value.Environment.StartsWith("IsolatedResearch-",StringComparison.Ordinal)||string.IsNullOrWhiteSpace(value.Operator)||value.ReviewerPublicKeys.Count==0)
            throw new InvalidOperationException("ISOLATED_OPERATOR_TRUST_REQUIRED");
        return value;
    }
    public CurrentResearchRights Rights()=>JsonSerializer.Deserialize<CurrentResearchRights>(File.ReadAllText(Settings().RightsFile))??throw new InvalidDataException("CURRENT_RIGHTS_REQUIRED");
    private GlobalHoldoutRegistry Registry()=>new(Settings().GlobalHoldoutRoot,clock);
    private ControlledResearchRequest Sealed()=>JsonSerializer.Deserialize<ControlledResearchRequest>(File.ReadAllText(Settings().SealedRequestFile))??throw new InvalidDataException("SEALED_REQUEST_REQUIRED");
    public ControlledResearchAuthority Authority()=>new(()=>{
        var settings=Settings();return new(settings.Operator,settings.Environment,settings.ReviewerPublicKeys,settings.RevokedGrantIds.ToHashSet(),settings.ApprovedGrantDigests.ToHashSet());
    },id=>{
        // Archive identifiers are opaque file names; no caller paths or URLs are accepted.
        if(string.IsNullOrWhiteSpace(id)||id.IndexOfAny(Path.GetInvalidFileNameChars())>=0||id is "." or ".."||id.Contains('/')||id.Contains('\\'))throw new InvalidDataException("INVALID_ARCHIVE_ID");
        return File.ReadAllBytes(Path.Combine(Path.GetFullPath(Settings().ArchiveRoot),id));
    },clock);
    public ModelResearchAuthorization ComponentAuthorization(ControlledResearchRequest request,bool oos=false) {
        var settings=Settings();var component=JsonSerializer.Deserialize<ComponentResearchRequest>(File.ReadAllText(oos?settings.OosComponentRequestFile:settings.ComponentRequestFile))??throw new InvalidDataException("COMPONENT_REQUEST_REQUIRED");
        if(!oos) {
            var plan=ModelWalkForward.Partition(request.Input.Protocol,request.Input.Sessions);
            if(plan.Status!="READY")throw new InvalidOperationException("INSUFFICIENT_REGISTERED_PARTITIONS");
            var last=plan.Folds.Max(f=>f.Validation.End);
            if(component.Source.Snapshots.Any(s=>s.Data.Identity.TradeDate>last)||component.Source.Outcomes.Series.Any(s=>s.Closes.Any(c=>c.Date>last))||
                component.Source.Groups.Any(g=>g.Date>last))throw new InvalidDataException("DEVELOPMENT_COMPONENT_SOURCE_CONTAINS_SEALED_VALUES");
        }
        return new ModelResearchAuthorization(new ComponentResearchAuthorization(new ComponentDatasetStore(settings.ComponentStoreRoot,settings.EvidenceRoot,settings.AuthorityRoot,settings.ClosureRoot),Rights,clock),component)
            .WithExecutionMetadataVerifier(input=>{
                if(ResearchMath.Digest(input)!=ResearchMath.Digest(request.Input))throw new InvalidDataException("EXECUTION_REQUEST_BINDING_MISMATCH");
                var authority=Authority();authority.Require(request.ExecutionGrant,"EXECUTION_METADATA",input.EvidenceClass,ResearchMath.Digest(request.Evidence.Execution));
                authority.RequireArchives(request.Evidence);HistoricalExecutionValidator.Require(request.Evidence,input);
            });
    }
    public ControlledDevelopmentReport Execute(ControlledResearchRequest request,string root,CancellationToken token=default)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(request.Protocol.Samples);
        if(request.Input.EvidenceClass!="RealApproved")throw new InvalidOperationException("OPERATOR_REAL_REQUEST_REQUIRED");
        var pipeline=new ControlledResearchPipeline(Authority(),clock,Registry());
        return new ControlledResearchStore(root).Execute(request,pipeline,ComponentAuthorization(request),token);
    }
    public HoldoutReservation Reserve(HoldoutScope scope,IndependentResearchGrant grant,CancellationToken token=default)
    {
        if(scope.EvidenceClass!="RealApproved")throw new InvalidOperationException("OPERATOR_REAL_REQUEST_REQUIRED");
        var inventory=JsonSerializer.Deserialize<SealedHoldoutInventory>(File.ReadAllText(Settings().SealedInventoryFile))??throw new InvalidDataException("SEALED_INVENTORY_REQUIRED");
        var authority=Authority();var source=inventory.Sources.ToLookup(s=>(s.PermanentInstrumentId,s.TradeDate));
        if(ResearchMath.Digest(scope)!=ResearchMath.Digest(inventory.Scope)||scope.Lineage.Any(p=>
            !source[(p.PermanentInstrumentId,p.Session)].Any(s=>s.PayloadDigest==p.CanonicalContentDigest)))throw new InvalidDataException("SEALED_SOURCE_LINEAGE_MISMATCH");
        return Registry().Reserve(scope,()=>{
            var rights=CurrentRealResearchReadiness.Evaluate(Rights(),clock.GetUtcNow());
            if(rights.Any(r=>r.Purpose is "ACQUIRE" or "STORE" or "RESEARCH"&&r.Status=="BLOCKED"))throw new InvalidOperationException("CURRENT_SOURCE_RIGHTS_REQUIRED");
            authority.Require(inventory.SourceGrant,"SEALED_SOURCE_INVENTORY","RealApproved",ResearchMath.Digest(inventory.Sources));
            authority.RequireArchives(inventory.Sources);authority.Require(grant,"HOLDOUT","RealApproved",ResearchMath.Digest(scope));
        },token);
    }
    public ControlledDevelopmentReport Replay(string root,Guid id,CancellationToken token=default) {
        var store=new ControlledResearchStore(root);var saved=store.Read(id);
        return store.Replay(id,new ControlledResearchPipeline(Authority(),clock,Registry()),ComponentAuthorization(saved.Request),token);
    }
    public ControlledModelFreeze Freeze(string root,Guid id,string weight,IndependentResearchGrant review) {
        var saved=new ControlledResearchStore(root).Read(id);var authority=Authority();
        new ControlledResearchPipeline(authority,clock,Registry()).Require(saved.Request,ComponentAuthorization(saved.Request));
        return new ControlledIndependentOos(authority,Registry(),clock).Freeze(saved.Request,saved.Report,weight,saved.Request.Holdout??throw new InvalidDataException("HOLDOUT_REQUIRED"),review);
    }
    public ControlledOosResult ExecuteOos(string root,ControlledModelFreeze frozen,IndependentResearchGrant consent,CancellationToken token=default) {
        var saved=new ControlledResearchStore(root).Read(frozen.RunId);var authority=Authority();
        var pipeline=new ControlledResearchPipeline(authority,clock,Registry());pipeline.Require(saved.Request,ComponentAuthorization(saved.Request));
        // Sealed prices, outcomes and their component authorization are loaded only after consent and atomic disclosure.
        return new ControlledIndependentOos(authority,Registry(),clock).Execute(saved.Request,saved.Report,frozen,saved.Request.Holdout??throw new InvalidDataException("HOLDOUT_REQUIRED"),consent,Sealed,pipeline,null,token,request=>ComponentAuthorization(request,true));
    }
}
