using System.Net;
using Azure;
using Azure.Search.Documents;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel;
using AIKnowledgeHub.Shared.Models;
using AIKnowledgeHub.Shared.Services;
using AIKnowledgeHub.Agents;

namespace AIKnowledgeHub.Functions.Functions;

public class ChatFunction
{
    private readonly IConfiguration _config;
    private readonly GovernanceService _governance;

    public ChatFunction(IConfiguration config, GovernanceService governance)
    {
        _config = config;
        _governance = governance;
    }

    [Function("Chat")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        var requestBody = await req.ReadFromJsonAsync<ChatRequest>();

        if (requestBody == null || string.IsNullOrWhiteSpace(requestBody.Message))
        {
            var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badResponse.WriteAsJsonAsync(new { error = "Message is required" });
            return badResponse;
        }

        var orchestratorKernel = CreateKernel();
        var dataKernel = CreateKernel();
        var knowledgeKernel = CreateKernel();

        var searchClient = new SearchClient(
            new Uri(_config["AZURE_SEARCH_ENDPOINT"]!),
            _config["AZURE_SEARCH_INDEX_NAME"]!,
            new AzureKeyCredential(_config["AZURE_SEARCH_API_KEY"]!));

        var fabricConnectionString = _config["FABRIC_SQL_CONNECTION_STRING"]!;

        var orchestrator = new OrchestratorAgent(
            orchestratorKernel,
            dataKernel,
            knowledgeKernel,
            fabricConnectionString,
            searchClient);

        var (chatResponse, audit) = await orchestrator.ProcessAsync(
            requestBody.Message, requestBody.SessionId);

        // Log to governance audit trail
        _governance.LogAudit(audit);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(chatResponse);
        return response;
    }

    private Kernel CreateKernel()
    {
        return Kernel.CreateBuilder()
            .AddAzureOpenAIChatCompletion(
                deploymentName: _config["AZURE_OPENAI_DEPLOYMENT_NAME"]!,
                endpoint: _config["AZURE_OPENAI_ENDPOINT"]!,
                apiKey: _config["AZURE_OPENAI_API_KEY"]!)
            .Build();
    }
}