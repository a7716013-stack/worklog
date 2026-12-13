using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Http;
using WorkJournal.Domain.Scoring;
using WorkJournal.Web.Models;
using WorkJournal.Web.Services;
namespace WorkJournal.Web.Security;
public static class LocalGuestHost
{
    public static bool Enabled(IConfiguration config) => config.GetValue<bool>("LocalGuest:Validated");
    public static bool SyntheticMarketData(IConfiguration config) => Enabled(config) && config.GetValue<bool>("LocalGuest:SyntheticMarketData");
    public static bool ResearchPreview(IConfiguration config) => Enabled(config) && config.GetValue<bool>("LocalGuest:ResearchPreview") &&
        new SqlConnectionStringBuilder(config.GetConnectionString("JournalDatabase")).InitialCatalog is "WorkJournal_LocalGuest_333" or "WorkJournal_LocalGuest_334" or "WorkJournal_LocalGuest_335" or "WorkJournal_LocalGuest_336" or "WorkJournal_LocalGuest_337";
    public static bool IsLoopback(HttpContext context) =>
        context.Connection.RemoteIpAddress is {} remote && IPAddress.IsLoopback(remote) &&
        context.Connection.LocalIpAddress is {} local && IPAddress.IsLoopback(local) &&
        context.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]" && !context.Request.PathBase.HasValue;
    public static void Configure(WebApplicationBuilder builder)
    {
        builder.Configuration["LocalGuest:Validated"]="false";
        if (!builder.Configuration.GetValue<bool>("LocalGuest:Enabled")) return;
        var sql = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("JournalDatabase"));
        if (!builder.Environment.IsDevelopment() || sql.InitialCatalog is not ("WorkJournal_LocalGuest_331" or "WorkJournal_LocalGuest_332" or "WorkJournal_LocalGuest_333" or "WorkJournal_LocalGuest_334" or "WorkJournal_LocalGuest_335" or "WorkJournal_LocalGuest_336" or "WorkJournal_LocalGuest_337") ||
            sql.DataSource is not (@".\SQLEXPRESS" or @"localhost\SQLEXPRESS") || !sql.IntegratedSecurity)
            throw new InvalidOperationException("Local guest requires Development and an explicitly allowed isolated local guest database.");
        builder.Configuration["LocalGuest:Validated"]="true";
        if (SyntheticMarketData(builder.Configuration)) builder.Configuration["MarketData:Enabled"]="false";
        builder.Configuration["StrategyCenter:Enabled"]="false";
        builder.Configuration["RadarTracking:SchedulerEnabled"]="false";
        builder.Configuration["InvestmentInsights:SchedulerEnabled"]="false";
    }
    public static void Register(WebApplicationBuilder builder)
    {
        if (!Enabled(builder.Configuration)) return;
        var database = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("JournalDatabase")).InitialCatalog;
        var cookie = database switch { "WorkJournal_LocalGuest_337" => "WorkJournal.LocalGuest.337", "WorkJournal_LocalGuest_336" => "WorkJournal.LocalGuest.336", "WorkJournal_LocalGuest_335" => "WorkJournal.LocalGuest.335", "WorkJournal_LocalGuest_334" => "WorkJournal.LocalGuest.334", "WorkJournal_LocalGuest_333" => "WorkJournal.LocalGuest.333", "WorkJournal_LocalGuest_332" => "WorkJournal.LocalGuest.332", _ => "WorkJournal.LocalGuest.331" };
        builder.Services.AddDataProtection().SetApplicationName(cookie);
        builder.Services.ConfigureApplicationCookie(o => { o.Cookie.Name=cookie; o.Cookie.SecurePolicy=CookieSecurePolicy.SameAsRequest; });
        if (SyntheticMarketData(builder.Configuration))
        {
            builder.Services.AddSingleton<IHttpMessageHandlerBuilderFilter, GuestNetworkFilter>();
            builder.Services.AddScoped<ITaiwanMarketRankingProvider, GuestRanking>();
            builder.Services.AddScoped<IRadarTrackingDataProvider, GuestTracking>();
        }
    }
}
public sealed class LocalGuestBoundary(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IConfiguration config)
    {
        if (LocalGuestHost.Enabled(config))
        {
            if (!LocalGuestHost.IsLoopback(context)) { context.Response.StatusCode=404; return; }
            if (context.Request.Path.StartsWithSegments("/Account/GoogleLogin") || context.Request.Path.StartsWithSegments("/Account/GoogleCallback") || context.Request.Path.StartsWithSegments("/signin-google")) { context.Response.StatusCode=404; return; }
        }
        await next(context);
    }
}
public sealed class GuestNetworkFilter : IHttpMessageHandlerBuilderFilter
{
    public Action<HttpMessageHandlerBuilder> Configure(Action<HttpMessageHandlerBuilder> next) => builder => { next(builder); builder.PrimaryHandler=new DenyNetwork(); };
    private sealed class DenyNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => throw new HttpRequestException("LOCAL_GUEST_EXTERNAL_NETWORK_DISABLED");
    }
}
public sealed class GuestRanking : ITaiwanMarketRankingProvider
{
    public Task<MarketSnapshot> GetAsync(CancellationToken ct)
    {
        var day=DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime);
        while(day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) day=day.AddDays(-1);
        return Task.FromResult(new MarketSnapshot(LocalGuestFixtures.Stocks.Select((s,i)=>new MarketQuote(s,day,100+i,1,1000000+i*10000)).ToArray(),[],["本機合成測試行情；非真實資料或研究績效。"],DateTimeOffset.UtcNow));
    }
}
public sealed class GuestTracking(FinMindStockService stocks) : IRadarTrackingDataProvider
{
    public Task<SwingBar[]> PricesAsync(string symbol,DateOnly from,DateOnly to,CancellationToken ct)=>stocks.TrackingPricesAsync(symbol,from,to,ct);
    public Task<RadarResearch> ResearchAsync(MarketRadarStock item,CancellationToken ct)=>Task.FromResult(new RadarResearch("合成測試",null,null,null,null,[]) { Warnings=["SYNTHETIC_FIXTURE_NOT_REAL_VALIDATION"] });
}
