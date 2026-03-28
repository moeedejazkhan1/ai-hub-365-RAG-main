using Azure.Search.Documents;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using AIKnowledgeHub.Plugins;

namespace AIKnowledgeHub.Agents;

public class KnowledgeAgent
{
    private readonly Kernel _kernel;

    public KnowledgeAgent(Kernel kernel, SearchClient searchClient)
    {
        _kernel = kernel;
        var plugin = new KnowledgePlugin(searchClient);
        _kernel.Plugins.AddFromObject(plugin);
    }

    public ChatCompletionAgent Build()
    {
        return new ChatCompletionAgent
        {
            Name = "KnowledgeAgent",
            Instructions =
                "You are a company knowledge specialist. " +
                "You answer questions about company policies, financial procedures, sales guidelines, " +
                "compliance rules, and operational manuals. " +
                "ALWAYS use the knowledge search tool to find relevant documents before answering. " +
                "Always cite the source document name in your response. " +
                "If no relevant documents are found, say so clearly.",
            Kernel = _kernel,
            Arguments = new KernelArguments(
                new AzureOpenAIPromptExecutionSettings
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                })
        };
    }
}