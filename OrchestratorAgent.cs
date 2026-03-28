using Azure.Search.Documents;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using AIKnowledgeHub.Shared.Models;
using System.Diagnostics;

namespace AIKnowledgeHub.Agents;

public class OrchestratorAgent
{
    private readonly ChatCompletionAgent _dataAgent;
    private readonly ChatCompletionAgent _knowledgeAgent;
    private readonly Kernel _kernel;

    public OrchestratorAgent(
        Kernel orchestratorKernel,
        Kernel dataKernel,
        Kernel knowledgeKernel,
        string fabricConnectionString,
        SearchClient searchClient)
    {
        _kernel = orchestratorKernel;
        _dataAgent = new StructuredDataAgent(dataKernel, fabricConnectionString).Build();
        _knowledgeAgent = new KnowledgeAgent(knowledgeKernel, searchClient).Build();
    }

    public async Task<(ChatResponse Response, AuditEntry Audit)> ProcessAsync(string userMessage, string? sessionId)
    {
        var stopwatch = Stopwatch.StartNew();
        var audit = new AuditEntry
        {
            UserQuery = userMessage,
            Timestamp = DateTime.UtcNow
        };

        var classification = await ClassifyIntent(userMessage);
        audit.Classification = classification;

        string reply;
        var agentsUsed = new List<string>();

        switch (classification)
        {
            case "data":
                reply = await InvokeAgent(_dataAgent, userMessage);
                agentsUsed.Add("StructuredDataAgent");
                break;

            case "knowledge":
                reply = await InvokeAgent(_knowledgeAgent, userMessage);
                agentsUsed.Add("KnowledgeAgent");
                break;

            case "both":
                var dataTask = InvokeAgent(_dataAgent, userMessage);
                var knowledgeTask = InvokeAgent(_knowledgeAgent, userMessage);
                await Task.WhenAll(dataTask, knowledgeTask);

                reply = await SynthesizeResponses(userMessage, dataTask.Result, knowledgeTask.Result);
                agentsUsed.Add("StructuredDataAgent");
                agentsUsed.Add("KnowledgeAgent");
                break;

            default:
                reply = await GeneralResponse(userMessage);
                agentsUsed.Add("GeneralKnowledge");
                break;
        }

        stopwatch.Stop();
        audit.AgentsInvoked = agentsUsed;
        audit.LatencyMs = stopwatch.ElapsedMilliseconds;

        var response = new ChatResponse
        {
            Reply = reply,
            SessionId = sessionId,
            AgentsUsed = agentsUsed,
            Classification = classification,
            Audit = audit
        };

        return (response, audit);
    }

    private async Task<string> ClassifyIntent(string userMessage)
    {
        var chatService = _kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory();
        history.AddSystemMessage(
            "Classify the user's message into exactly one category. Respond with ONLY one word:\n" +
            "- 'data' if asking about sales numbers, revenue, customer details, purchase orders, order quantities, financial metrics, or any business data that requires querying a database\n" +
            "- 'knowledge' if asking about company policies, procedures, guidelines, compliance rules, or internal documentation\n" +
            "- 'both' if the question requires both business data AND policy/procedure information\n" +
            "- 'general' if it's a general question not related to either\n" +
            "Respond with only: data, knowledge, both, or general");
        history.AddUserMessage(userMessage);

        var result = await chatService.GetChatMessageContentAsync(history);
        return result.Content?.Trim().ToLower() ?? "general";
    }

    private async Task<string> InvokeAgent(ChatCompletionAgent agent, string userMessage)
    {
        var chatService = agent.Kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory();
        history.AddSystemMessage(agent.Instructions ?? string.Empty);
        history.AddUserMessage(userMessage);

        var settings = new Microsoft.SemanticKernel.Connectors.AzureOpenAI.AzureOpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };

        var result = await chatService.GetChatMessageContentAsync(history, settings, agent.Kernel);
        return result.Content ?? "No response generated.";
    }

    private async Task<string> SynthesizeResponses(
        string userMessage, string dataResponse, string knowledgeResponse)
    {
        var chatService = _kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory();
        history.AddSystemMessage(
            "You are a helpful assistant that synthesizes information from multiple sources. " +
            "Combine the following responses into a single, coherent answer. " +
            "Clearly distinguish between business data and policy information.");
        history.AddUserMessage(
            $"Original question: {userMessage}\n\n" +
            $"Business Data:\n{dataResponse}\n\n" +
            $"Policy Information:\n{knowledgeResponse}");

        var result = await chatService.GetChatMessageContentAsync(history);
        return result.Content ?? "Unable to synthesize responses.";
    }

    private async Task<string> GeneralResponse(string userMessage)
    {
        var chatService = _kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory();
        history.AddSystemMessage(
            "You are an enterprise knowledge assistant. " +
            "Answer general questions helpfully and professionally.");
        history.AddUserMessage(userMessage);

        var result = await chatService.GetChatMessageContentAsync(history);
        return result.Content ?? "No response generated.";
    }
}