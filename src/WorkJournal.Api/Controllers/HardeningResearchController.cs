using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorkJournal.Api.Contracts;
using WorkJournal.Api.Services;
using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
namespace WorkJournal.Api.Controllers;
[ApiController,Route("api/v1/research/model-runs"),Authorize(Policy="ApiAuthorityAdmin"),EnableRateLimiting("ReadPolicy")]
public sealed class HardeningResearchController(HardeningReadService reader,ControlledResearchReadService controlled):ControllerBase
{
    [HttpGet("{id}/controlled-readiness")]public ActionResult<ControlledReadinessSummary> Controlled(Guid id)=>controlled.Summary(id);
    [HttpGet("{id}/source-lineage")]public ActionResult<SourceLineageSummary> Lineage(Guid id)=>controlled.Lineage(id);
    [HttpGet("{id}/rights-evaluation")]public ActionResult<PageDto<RightsEvaluationSummary>> Rights(Guid id,[FromQuery]PageQuery query)=>PageDto<RightsEvaluationSummary>.From(controlled.Rights(id),query);
    [HttpGet("{id}/real-baseline")]public ActionResult<PageDto<ChampionSummary>> RealBaseline(Guid id,[FromQuery]PageQuery query)=>PageDto<ChampionSummary>.From(controlled.Baseline(id),query);
    [HttpGet("{id}/trade-sample-validity")]public ActionResult<PageDto<TradeSampleSummary>> Samples(Guid id,[FromQuery]PageQuery query)=>PageDto<TradeSampleSummary>.From(controlled.Samples(id),query);
    [HttpGet("{id}/holdout-governance")]public ActionResult<HoldoutGovernanceSummary> Holdout(Guid id)=>controlled.Holdout(id);
    [HttpGet("{id}/hardening")]public ActionResult<HardeningSummary> Summary(Guid id)=>reader.Summary(id);
    [HttpGet("{id}/execution-funnel")]public ActionResult<PageDto<FunnelStage>> Funnel(Guid id,[FromQuery]PageQuery query,[FromQuery]string? modelIdentity)=>
        PageDto<FunnelStage>.From(Funnels(reader.Find(id)).SelectMany(f=>f.Stages).Where(s=>modelIdentity is null||s.ModelIdentity==modelIdentity),query);
    [HttpGet("{id}/score-distribution")]public ActionResult<PageDto<ScoreDistribution>> Distribution(Guid id,[FromQuery]PageQuery query,[FromQuery]string? modelIdentity)=>
        PageDto<ScoreDistribution>.From(Funnels(reader.Find(id)).SelectMany(f=>f.Distributions).Where(s=>modelIdentity is null||s.ModelIdentity==modelIdentity),query);
    [HttpGet("{id}/rejections")]public ActionResult<PageDto<ExecutionRejection>> Rejections(Guid id,[FromQuery]PageQuery query)=>PageDto<ExecutionRejection>.From(Funnels(reader.Find(id)).SelectMany(f=>f.Rejections),query);
    [HttpGet("{id}/weight-stability")]public ActionResult<PageDto<WeightStabilityResult>> Weights(Guid id,[FromQuery]PageQuery query)=>PageDto<WeightStabilityResult>.From(reader.Find(id).Robust.Weights,query);
    [HttpGet("{id}/boundary-sensitivity")]public ActionResult<PageDto<BoundarySensitivityResult>> Boundary(Guid id,[FromQuery]PageQuery query)=>PageDto<BoundarySensitivityResult>.From(reader.Find(id).Robust.Perturbations,query);
    [HttpGet("{id}/rebalance")]public ActionResult<PageDto<RebalanceRow>> Rebalance(Guid id,[FromQuery]PageQuery query)=>PageDto<RebalanceRow>.From(reader.Find(id).Rebalance.Rebalance,query);
    [HttpGet("{id}/accounting")]public ActionResult<PageDto<DailyAccounting>> Accounting(Guid id,[FromQuery]PageQuery query)=>PageDto<DailyAccounting>.From(reader.Find(id).Rebalance.Accounting,query);
    [HttpGet("{id}/risk-exposure")]public ActionResult<PageDto<DailyRisk>> Risk(Guid id,[FromQuery]PageQuery query)=>PageDto<DailyRisk>.From(reader.Find(id).Rebalance.Risk,query);
    [HttpGet("{id}/cost-stress")]public ActionResult<PageDto<CostStressResult>> Costs(Guid id,[FromQuery]PageQuery query)=>PageDto<CostStressResult>.From(reader.Find(id).CostStress,query);
    [HttpGet("{id}/corporate-actions")]public ActionResult<PageDto<CorporateActionRecord>> Actions(Guid id,[FromQuery]PageQuery query)=>PageDto<CorporateActionRecord>.From(reader.Find(id).CorporateActions.Actions,query);
    [HttpGet("{id}/data-readiness")]public ActionResult<HardeningDataReadiness> DataReadiness(Guid id)=>reader.Find(id).DataReadiness??throw new ApiFault(503,"DATA_NOT_READY");
    [HttpGet("{id}/champion-challenger")]public ActionResult<PageDto<ChampionSummary>> Comparison(Guid id,[FromQuery]PageQuery query)=>PageDto<ChampionSummary>.From(reader.Find(id).Comparison.Select(HardeningReadService.Summary),query);
    [HttpGet("{id}/promotion-readiness")]public ActionResult<PageDto<PromotionGate>> Promotion(Guid id,[FromQuery]PageQuery query)=>PageDto<PromotionGate>.From(reader.Find(id).Promotion,query);
    private static IEnumerable<ExecutionFunnelReport> Funnels(HardeningReport r)=>new[]{r.HistoricalFunnel}.Concat(r.DevelopmentFunnels);
}
