using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public static class TradeSamplePolicyFloor
{
    public const string Version="Phase4W2Floor-v1";
    public static void RequirePolicyFloor(TradeSamplePolicy policy)
    {
        if(policy.Version!="ClosedPositionCycles-v1"||policy.MinimumClosedCycles<20||policy.MinimumInstruments<5||policy.MinimumCoverage<.90m||policy.MinimumCoverage>1)
            throw new InvalidOperationException("TRADE_SAMPLE_POLICY_BELOW_FLOOR");
    }
    public static string Classify(TradeSamplePolicy policy,int fills,int cycles,int instruments,decimal coverage,bool dataBlocked=false,bool failed=false)
    {
        RequirePolicyFloor(policy);
        return ResearchValidity.Classify(policy,fills,cycles,instruments,coverage,failed:failed,dataBlocked:dataBlocked);
    }
}
public sealed record ResearchModelLimitations(string ExecutionModel="ConservativeDailyOpen-v1",string Evidence="DailyOHLCVSimulation",
    bool IntradayOrderBookValidated=false,bool BrokerFillValidated=false,bool GuaranteedExecution=false,
    string RiskBudgetModel="DiagonalCovarianceApproximation",bool FullCovarianceValidated=false,bool CrossAssetCovarianceOptimization=false);
public sealed record GateVerificationReceipt(string GateCode,Guid RunId,string EvidenceClass,string SourceDigest,string VerifierVersion,
    DateTimeOffset VerifiedAt,string Status,string[] ReasonCodes,string[] SupportingReceipts,string Digest);
public sealed record ResearchGateEvidenceSet(Guid RunId,string EvidenceClass,string SourceDigest,GateVerificationReceipt[] Gates,string Digest);

// Receipts are computed by named verifiers, never accepted as proof of authorization from request JSON.
public static class ResearchGateVerifier
{
    public static readonly string[] Required=["ProviderRights","DatasetEligibility","PITIntegrity","ComponentCompleteness","SampleSufficiency",
        "PartitionIsolation","ExecutionCostIntegrity","ReplayIntegrity","ExecutionMetadataEligibility","CorporateActionEligibility","TradeSampleValidity","ComparisonCohortIntegrity"];
    public static GateVerificationReceipt Verify(string code,Guid run,string evidence,string source,DateTimeOffset at,Func<bool>? verifier,string[] supporting)
    {
        if(!Required.Contains(code,StringComparer.Ordinal))throw new InvalidOperationException("UNKNOWN_RESEARCH_GATE");
        if(run==Guid.Empty||evidence is not ("Synthetic" or "RealApproved")||string.IsNullOrWhiteSpace(source))throw new ArgumentException("GATE_IDENTITY_REQUIRED");
        var status="BLOCKED";string[] reasons=["MISSING_GATE_EVIDENCE"];
        if(verifier is not null&&supporting.Length>0&&supporting.All(x=>!string.IsNullOrWhiteSpace(x))) {
            try {status=verifier()?"PASS":"FAIL";reasons=status=="PASS"?[]:["GATE_VERIFICATION_FAILED"];}
            catch(Exception e)when(e is ArgumentException or InvalidOperationException or System.IO.IOException or InvalidDataException){status="FAIL";reasons=["GATE_VERIFICATION_FAILED"];}
        }
        var receipt=new GateVerificationReceipt(code,run,evidence,source,"EvidenceVerifier-4W2-v1/"+code,at,status,reasons,supporting,"");
        return receipt with{Digest=ResearchMath.Digest(receipt)};
    }
    public static ResearchGateEvidenceSet Assemble(Guid run,string evidence,string source,GateVerificationReceipt[] gates)
    {
        if(gates.Length!=Required.Length||!gates.Select(g=>g.GateCode).Order().SequenceEqual(Required.Order())||
            gates.Any(g=>g.RunId!=run||g.EvidenceClass!=evidence||g.SourceDigest!=source||g.Digest!=ResearchMath.Digest(g with{Digest=""})))
            throw new InvalidDataException("GATE_RECEIPT_BINDING_MISMATCH");
        var result=new ResearchGateEvidenceSet(run,evidence,source,gates,"");return result with{Digest=ResearchMath.Digest(result)};
    }
    public static void RequireEligible(ResearchGateEvidenceSet set,TradeSamplePolicy policy,string evidence)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(policy);
        if(set.Digest!=Assemble(set.RunId,set.EvidenceClass,set.SourceDigest,set.Gates).Digest||set.EvidenceClass!=evidence||set.Gates.Any(g=>g.Status!="PASS"))
            throw new InvalidOperationException("RESEARCH_HARD_GATES_NOT_PASSED");
    }
}

public sealed record HoldoutEvidencePoint(string Provider,string Dataset,string PermanentInstrumentId,DateOnly Session,string CanonicalContentDigest);
public sealed record HoldoutScope(Guid RunId,string EvidenceClass,string DatasetSnapshotId,string ResearchFamily,string ModelIdentity,
    DateOnly Start,DateOnly End,int Horizon,int Embargo,DateOnly[] Calendar,HoldoutEvidencePoint[] Lineage,string Version="HoldoutLineage-v1")
{
    public (DateOnly Start,DateOnly End) ContaminationWindow() {
        if(RunId==Guid.Empty||EvidenceClass is not ("Synthetic" or "RealApproved")||string.IsNullOrWhiteSpace(DatasetSnapshotId)||
            string.IsNullOrWhiteSpace(ResearchFamily)||string.IsNullOrWhiteSpace(ModelIdentity)||Version!="HoldoutLineage-v1"||Start>End||Horizon<1||Embargo<0||
            !Calendar.SequenceEqual(Calendar.Distinct().Order())||Lineage.Length==0)throw new InvalidDataException("LINEAGE_UNVERIFIABLE");
        int start=Array.IndexOf(Calendar,Start),end=Array.IndexOf(Calendar,End);
        if(start<Embargo||end<start||end+Horizon+Embargo>=Calendar.Length)throw new InvalidDataException("CONTAMINATION_CALENDAR_INCOMPLETE");
        if(Lineage.Any(p=>string.IsNullOrWhiteSpace(p.Provider)||string.IsNullOrWhiteSpace(p.Dataset)||string.IsNullOrWhiteSpace(p.PermanentInstrumentId)||
            p.CanonicalContentDigest.Length!=64||!p.CanonicalContentDigest.All(Uri.IsHexDigit))||
            Lineage.GroupBy(p=>(p.Provider,p.Dataset,p.PermanentInstrumentId,p.Session)).Any(g=>g.Count()!=1))throw new InvalidDataException("LINEAGE_UNVERIFIABLE");
        var window=(Start:Calendar[start-Embargo],End:Calendar[end+Horizon+Embargo]);
        foreach(var instrument in Lineage.Select(p=>p.PermanentInstrumentId).Distinct())
            if(Calendar.Where(d=>d>=window.Start&&d<=window.End).Any(d=>!Lineage.Any(p=>p.PermanentInstrumentId==instrument&&p.Session==d)))
                throw new InvalidDataException("LINEAGE_COVERAGE_INCOMPLETE");
        return window;
    }
    public static bool Overlaps(HoldoutScope a,HoldoutScope b) {
        var x=a.ContaminationWindow();var y=b.ContaminationWindow();
        if(a.EvidenceClass!=b.EvidenceClass||x.End<y.Start||y.End<x.Start)return false;
        // Provider aliases and repackaging must not create fresh holdouts for the same instrument/session.
        return a.Lineage.Any(p=>b.Lineage.Any(q=>p.Session==q.Session&&(p.PermanentInstrumentId==q.PermanentInstrumentId||p.CanonicalContentDigest==q.CanonicalContentDigest)));
    }
}
