using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record CorporateActionRecord(string Id,string Instrument,string Kind,DateOnly AnnouncementDate,DateOnly EffectiveDate,DateOnly RecordDate,
    DateOnly PaymentDate,DateTimeOffset PublishedAt,DateTimeOffset AvailableAt,string RevisionId,string RawDigest,string PermissionDigest,
    decimal ShareFactor=1,decimal CashPerShare=0,string? NewInstrument=null,DateOnly? ResumeDate=null,string PriceBasis="Raw");
public sealed record CorporateActionArchive(string Version,string EvidenceClass,CorporateActionRecord[] Actions,string Digest);
public static class CorporateActionValidation
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CorporateActionArchive,object> ApprovedInstances=new();
    // Only the trusted Application adapter may construct this transient capability after current authority and archive checks.
    // Deserializing a RealApproved label cannot recreate it.
    internal static CorporateActionArchive CreateApproved(CorporateActionRecord[] actions) {
        Validate(actions);var archive=new CorporateActionArchive("CorporateActionArchive-v1","RealApproved",actions,"");
        archive=archive with{Digest=ResearchMath.Digest(archive)};ApprovedInstances.Add(archive,new object());return archive;
    }
    public static CorporateActionArchive Create(string evidenceClass,CorporateActionRecord[] actions) {
        if(evidenceClass!="Synthetic")throw new InvalidOperationException("INDEPENDENT_APPROVED_CORPORATE_ACTION_SOURCE_REQUIRED");
        Validate(actions);var archive=new CorporateActionArchive("CorporateActionArchive-v1",evidenceClass,actions,"");
        return archive with{Digest=ResearchMath.Digest(archive)};
    }
    public static void Require(CorporateActionArchive archive) {
        if((archive.EvidenceClass!="Synthetic"&&!ApprovedInstances.TryGetValue(archive,out _))||archive.Digest!=ResearchMath.Digest(archive with{Digest=""}))throw new InvalidDataException("CORPORATE_ACTION_ARCHIVE_NOT_APPROVED_OR_TAMPERED");
        Validate(archive.Actions);
    }
    private static void Validate(CorporateActionRecord[] actions) {
        if(actions.GroupBy(a=>a.Id).Any(g=>g.Count()>1)||actions.Any(a=>
            a.Kind is not ("CashDividend" or "StockDividend" or "StockSplit" or "CapitalReduction" or "Suspension" or "Delisting" or "IdentityChange")||
            a.ShareFactor<=0||a.CashPerShare<0||a.PriceBasis!="Raw"||a.AnnouncementDate>a.EffectiveDate||a.RecordDate>a.PaymentDate||
            a.PublishedAt>a.AvailableAt||a.AvailableAt>new DateTimeOffset(a.EffectiveDate.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero)||
            (a.Kind is "CashDividend" or "StockDividend")&&a.AvailableAt>new DateTimeOffset(a.RecordDate.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero)||
            a.Kind=="IdentityChange"&&string.IsNullOrWhiteSpace(a.NewInstrument)||a.ResumeDate<=a.EffectiveDate||
            new[]{a.Id,a.Instrument,a.RevisionId,a.RawDigest,a.PermissionDigest}.Any(string.IsNullOrWhiteSpace)))
            throw new ArgumentException("INVALID_CORPORATE_ACTION_DATES_IDENTITY_OR_BASIS");
    }
}
