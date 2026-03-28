using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using AIKnowledgeHub.Shared.Services;

namespace AIKnowledgeHub.Functions.Functions;

public class GovernanceFunction
{
    private readonly GovernanceService _governance;

    public GovernanceFunction(GovernanceService governance)
    {
        _governance = governance;
    }

    [Function("Governance")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        var report = _governance.GetGovernanceReport();
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json");
        await response.WriteStringAsync(report);
        return response;
    }

    [Function("AuditLog")]
    public async Task<HttpResponseData> GetAuditLog(
        [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        var logs = _governance.GetAuditLog();
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(logs);
        return response;
    }
}