using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using AIKnowledgeHub.Plugins;

namespace AIKnowledgeHub.Agents;

public class StructuredDataAgent
{
    private readonly Kernel _kernel;

    public StructuredDataAgent(Kernel kernel, string connectionString)
    {
        _kernel = kernel;
        var plugin = new StructuredDataPlugin(connectionString);
        _kernel.Plugins.AddFromObject(plugin);
    }

    public ChatCompletionAgent Build()
    {
        return new ChatCompletionAgent
        {
            Name = "StructuredDataAgent",
            Instructions =
                "You are a business data analyst with access to the company's data warehouse. " +
                "You can query sales transactions, customer accounts, purchase orders, and financial KPIs. " +
                "When a user asks about business data, generate a T-SQL SELECT query and use the query_business_data tool. " +
                "Always use TOP 100 to limit results. " +
                "Present results in a clear, summarized format with key insights. " +
                "If a query fails, explain the error and suggest a corrected approach.",
            Kernel = _kernel,
            Arguments = new KernelArguments(
                new AzureOpenAIPromptExecutionSettings
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                })
        };
    }
}