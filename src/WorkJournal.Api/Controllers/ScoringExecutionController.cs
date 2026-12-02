using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorkJournal.Api.Contracts;
using WorkJournal.Api.Services;
using WorkJournal.Application.Scoring;
namespace WorkJournal.Api.Controllers;

[ApiController,Route("api/v1/scoring/execution"),Authorize(Policy="ApiAuthorityAdmin"),EnableRateLimiting("ReadPolicy")]
public sealed class ScoringExecutionController(ScoringExecutionReadService reader):ControllerBase
{
    [HttpGet("readiness")]
    public ActionResult<ScoringExecutionReadiness> Readiness()=>reader.Readiness();
    [HttpGet("snapshots")]
    public ActionResult<PageDto<ScoringSnapshotSummary>> Snapshots([FromQuery]PageQuery query)=>PageDto<ScoringSnapshotSummary>.From(reader.Read().Select(ScoringExecutionReadService.Summary),query);
    [HttpGet("comparisons/{runId}")]
    public ActionResult<PageDto<RankedComparison>> Comparisons(Guid runId,[FromQuery]PageQuery query)=>PageDto<RankedComparison>.From(reader.Find(runId).Ranking.Rows,query);
    [HttpGet("rankings/{runId}")]
    public ActionResult<RankingSummary> Rankings(Guid runId)=>ScoringExecutionReadService.Summary(reader.Find(runId)).Ranking;
    [HttpGet("research")]
    public ActionResult<PageDto<ResearchExecutionSummary>> Research([FromQuery]PageQuery query)=>PageDto<ResearchExecutionSummary>.From(reader.Research(),query);
}
