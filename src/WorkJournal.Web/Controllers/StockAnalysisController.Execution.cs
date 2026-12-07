using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace WorkJournal.Web.Controllers;
public partial class StockAnalysisController
{
    [Authorize(Roles="Administrator"),HttpGet,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult ScoringExecution()=>View();
    [Authorize(Roles="Administrator"),HttpGet,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult ComponentResearch()=>View();
    [Authorize(Roles="Administrator"),HttpGet,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult ModelResearch()=>View();
}
