using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorkJournal.Api.Contracts;
using WorkJournal.Api.Services;
using WorkJournal.Domain.Research;
namespace WorkJournal.Api.Controllers;
[ApiController,Route("api/v1/research/component-runs"),Authorize(Policy="ApiAuthorityAdmin"),EnableRateLimiting("ReadPolicy")]
public sealed class ComponentResearchController(ComponentResearchReadService reader):ControllerBase
{
    [HttpGet("overview")]public ActionResult<ComponentWorkspaceSummary> Overview()=>reader.Overview();
    [HttpGet]public ActionResult<PageDto<ComponentRunSummary>> Runs([FromQuery]PageQuery query)=>PageDto<ComponentRunSummary>.From(reader.Read().Select(ComponentResearchReadService.Summary),query);
    [HttpGet("{id}/features")]public ActionResult<PageDto<FeatureResearchSummary>> Features(Guid id,[FromQuery]PageQuery query)=>PageDto<FeatureResearchSummary>.From(ComponentResearchReadService.Features(reader.Find(id)),query);
    [HttpGet("{id}/components")]public ActionResult<PageDto<ResearchDiagnostic>> Components(Guid id,[FromQuery]PageQuery query){var r=reader.Find(id);return PageDto<ResearchDiagnostic>.From(r.BaselineMetrics.Where(m=>r.Components.Contains(m.Metric.Variable)),query);}
    [HttpGet("{id}/calibrations")]public ActionResult<PageDto<CalibrationResult>> Calibrations(Guid id,[FromQuery]PageQuery query)=>PageDto<CalibrationResult>.From(reader.Find(id).Attempts.SelectMany(a=>a.Calibrations),query);
    [HttpGet("{id}/calibrations/{calibrationId}")]public ActionResult<CalibrationResult> Calibration(Guid id,Guid calibrationId)=>reader.Find(id).Attempts.SelectMany(a=>a.Calibrations).SingleOrDefault(c=>c.CalibrationRunId==calibrationId)??throw new ApiFault(404,"RESOURCE_NOT_FOUND");
    [HttpGet("{id}/sensitivity")]public ActionResult<PageDto<ResearchAttempt>> Sensitivity(Guid id,[FromQuery]PageQuery query)=>PageDto<ResearchAttempt>.From(reader.Find(id).Attempts.Select(a=>a with{Calibrations=[]}),query);
    [HttpGet("{id}/correlations")]public ActionResult<PageDto<CorrelationCell>> Correlations(Guid id,[FromQuery]PageQuery query)=>PageDto<CorrelationCell>.From(reader.Find(id).Correlations,query);
    [HttpGet("{id}/candidates")]public ActionResult<PageDto<CandidateComparison>> Candidates(Guid id,[FromQuery]PageQuery query)=>PageDto<CandidateComparison>.From(reader.Find(id).Comparisons,query);
}
