using System.Security.Cryptography;
using System.Text;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public sealed record IndependentResearchGrant(string Id,string Reviewer,string Operator,string Environment,string Purpose,string EvidenceClass,
    string PayloadDigest,DateTimeOffset ValidFrom,DateTimeOffset ExpiresAt,string KeyId,string Signature);
public sealed record TrustedResearchConfiguration(string Operator,string Environment,IReadOnlyDictionary<string,string> ReviewerPublicKeys,
    IReadOnlySet<string> RevokedGrantIds,IReadOnlySet<string> ApprovedGrantDigests);
public sealed record RightsVerificationReceipt(string Purpose,string GrantId,string PayloadDigest,DateTimeOffset VerifiedAt,string Reviewer,string Digest);

// Configuration and raw archive storage are supplied by the trusted host, not HTTP/CLI request fields.
public sealed class ControlledResearchAuthority(Func<TrustedResearchConfiguration> configuration,Func<string,byte[]> readApprovedArchive,TimeProvider clock)
{
    public RightsVerificationReceipt Require(IndependentResearchGrant grant,string purpose,string evidence,string payload)
    {
        var config=configuration();var now=clock.GetUtcNow();
        if(string.IsNullOrWhiteSpace(config.Operator)||string.IsNullOrWhiteSpace(config.Environment)||grant.Operator!=config.Operator||grant.Environment!=config.Environment||
            string.Equals(grant.Operator,grant.Reviewer,StringComparison.OrdinalIgnoreCase)||string.IsNullOrWhiteSpace(grant.Reviewer)||
            grant.Purpose!=purpose||grant.EvidenceClass!=evidence||grant.PayloadDigest!=payload||grant.ValidFrom>now||grant.ExpiresAt<=now||grant.ValidFrom>=grant.ExpiresAt||
            config.RevokedGrantIds.Contains(grant.Id)||!config.ApprovedGrantDigests.Contains(ResearchMath.Digest(grant))||
            !config.ReviewerPublicKeys.TryGetValue(grant.KeyId,out var pem))throw new InvalidOperationException("INDEPENDENT_CURRENT_RESEARCH_GRANT_REQUIRED");
        using var key=RSA.Create();key.ImportFromPem(pem);
        try {
            if(!key.VerifyData(Encoding.UTF8.GetBytes(ResearchMath.Digest(grant with{Signature=""})),Convert.FromBase64String(grant.Signature),HashAlgorithmName.SHA256,RSASignaturePadding.Pss))
                throw new InvalidOperationException("REVIEWER_SIGNATURE_INVALID");
        }catch(FormatException){throw new InvalidOperationException("REVIEWER_SIGNATURE_INVALID");}
        var receipt=new RightsVerificationReceipt(purpose,grant.Id,payload,now,grant.Reviewer,"");return receipt with{Digest=ResearchMath.Digest(receipt)};
    }
    public void RequireArchives(HistoricalResearchEvidence evidence)
        =>RequireArchives(evidence.Sources);
    public void RequireArchives(HistoricalSourceRow[] sources)
    {
        foreach(var source in sources.DistinctBy(s=>(s.ArchiveId,s.RawContentDigest))) {
            var raw=readApprovedArchive(source.ArchiveId);
            if(Convert.ToHexString(SHA256.HashData(raw))!=source.RawContentDigest)throw new InvalidDataException("RAW_ARCHIVE_DIGEST_MISMATCH");
        }
    }
}
public sealed record ControlledResearchRequest(ModelResearchInput Input,HardeningProtocol Protocol,HistoricalResearchEvidence Evidence,
    IndependentResearchGrant DatasetGrant,IndependentResearchGrant ExecutionGrant,IndependentResearchGrant CorporateActionGrant,
    Dictionary<string,ModelSignal[]> LegacySignals,IndependentResearchGrant LegacyGrant)
{
    public ApprovedLegacyObservation[] LegacyObservations {get;init;}=[];
    public HoldoutReservation? Holdout {get;init;}
    public IndependentResearchGrant? HoldoutGrant {get;init;}
}
public sealed class ApprovedCorporateActionAdapter(ControlledResearchAuthority authority)
{
    public CorporateActionArchive Adapt(ControlledResearchRequest request)
    {
        authority.Require(request.CorporateActionGrant,"CORPORATE_ACTION",request.Input.EvidenceClass,ResearchMath.Digest(request.Evidence.CorporateActions));
        authority.RequireArchives(request.Evidence);
        HistoricalExecutionValidator.Require(request.Evidence,request.Input);
        return request.Input.EvidenceClass=="RealApproved"?CorporateActionValidation.CreateApproved(request.Evidence.CorporateActions):
            CorporateActionValidation.Create("Synthetic",request.Evidence.CorporateActions);
    }
}
