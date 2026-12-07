using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorkJournal.Api.Contracts;
using WorkJournal.Api.Services;
using WorkJournal.Domain.Research;
namespace WorkJournal.Api.Controllers;
[ApiController,Route("api/v1/research/model-runs"),Authorize(Policy="ApiAuthorityAdmin"),EnableRateLimiting("ReadPolicy")]
public sealed class ModelResearchController(ModelResearchReadService reader):ControllerBase
{
    [HttpGet("overview")]public ActionResult<ModelWorkspaceSummary> Overview()=>reader.Overview();
    [HttpGet]public ActionResult<PageDto<ModelRunSummary>> Runs([FromQuery]PageQuery query)=>PageDto<ModelRunSummary>.From(reader.Read().Select(ModelResearchReadService.Summary),query);
    [HttpGet("{id}/diagnostics")]public ActionResult<PageDto<CalibrationDiagnosticRecord>> Diagnostics(Guid id,[FromQuery]PageQuery query)=>PageDto<CalibrationDiagnosticRecord>.From(reader.Find(id).Diagnostics,query);
    [HttpGet("{id}/weights")]public ActionResult<PageDto<ModelWeightHistory>> Weights(Guid id,[FromQuery]PageQuery query)=>PageDto<ModelWeightHistory>.From(reader.Find(id).Folds.SelectMany(f=>f.Searches.SelectMany(s=>s.Attempts.Select(a=>new ModelWeightHistory(f.Fold.Id,s.Request.Method,a)))),query);
    [HttpGet("{id}/backtests")]public ActionResult<PageDto<ModelBacktestSummary>> Backtests(Guid id,[FromQuery]PageQuery query)=>PageDto<ModelBacktestSummary>.From(reader.Find(id).Folds.SelectMany(f=>f.Candidates)
        .Select(c=>new ModelBacktestSummary(c.Id,c.Fold,c.Weights.Id,c.Backtest.NetReturn,c.Backtest.GrossReturn,c.Backtest.Commission,c.Backtest.Tax,c.Backtest.Slippage,c.Backtest.Turnover,c.Backtest.OpenPositions,c.Performance)),query);
    [HttpGet("{id}/equity")]public ActionResult<PageDto<EquitySnapshot>> Equity(Guid id,[FromQuery]PageQuery query,[FromQuery]string? candidateId)=>PageDto<EquitySnapshot>.From(ModelResearchReadService.Candidate(reader.Find(id),candidateId).Backtest.Equity,query);
    [HttpGet("{id}/trades")]public ActionResult<PageDto<TradeLedgerEntry>> Trades(Guid id,[FromQuery]PageQuery query,[FromQuery]string? candidateId)=>PageDto<TradeLedgerEntry>.From(ModelResearchReadService.Candidate(reader.Find(id),candidateId).Backtest.Trades,query);
    [HttpGet("{id}/folds")]public ActionResult<PageDto<ModelFoldCalibrationSummary>> Folds(Guid id,[FromQuery]PageQuery query)=>PageDto<ModelFoldCalibrationSummary>.From(reader.Find(id).Folds.Select(f=>new ModelFoldCalibrationSummary(f.Fold,f.InnerParameters,f.FinalParameters,f.SelectedByInnerTrain)),query);
    [HttpGet("{id}/regimes")]public ActionResult<PageDto<RegimeResearchResult>> Regimes(Guid id,[FromQuery]PageQuery query)=>PageDto<RegimeResearchResult>.From(reader.Find(id).Regimes,query);
    [HttpGet("{id}/thresholds")]public ActionResult<PageDto<ThresholdResearchResult>> Thresholds(Guid id,[FromQuery]PageQuery query)=>PageDto<ThresholdResearchResult>.From(reader.Find(id).Thresholds,query);
    [HttpGet("{id}/comparison")]public ActionResult<PageDto<ModelComparisonSummary>> Comparison(Guid id,[FromQuery]PageQuery query)=>PageDto<ModelComparisonSummary>.From(reader.Find(id).Comparison,query);
    [HttpGet("{id}/selection")]public ActionResult<ModelSelectionSummary> Selection(Guid id)=>reader.Selection(id);
    [HttpGet("{id}/oos")]public ActionResult<ModelOosSummary> Oos(Guid id)=>reader.Oos(id);
}
