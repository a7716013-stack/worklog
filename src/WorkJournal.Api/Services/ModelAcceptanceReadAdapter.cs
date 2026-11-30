using WorkJournal.Application.Scoring;
using WorkJournal.Api.Contracts;
namespace WorkJournal.Api.Services;
public sealed class ModelAcceptanceReadAdapter(Phase4RReadAdapter parent, FormulaResearchService governance)
{
    public ModelAcceptanceReport Read()
    {
        governance.RequireUnapprovedSnapshot();
        try { return ModelAcceptanceProjection.Create(parent.Read(), ReadMapping.Health().CommitSha ?? throw new InvalidDataException("SOURCE_SHA_REQUIRED"), DateTimeOffset.UtcNow); }
        catch(Exception e) when(e is IOException or InvalidDataException or ArgumentException or InvalidOperationException or NullReferenceException)
        { throw new ApiFault(503,"DATA_NOT_READY"); }
    }
}
