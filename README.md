# Enterprise AI Knowledge Hub with Fabric Data Intelligence

A production-grade enterprise knowledge platform that unifies structured business data from D365 F&O (via Microsoft Fabric Lakehouse) with unstructured company documents (via Azure AI Search RAG), featuring Agent 365 governance patterns for enterprise-ready AI deployment.

## Overview

This project demonstrates a unified knowledge platform where employees ask questions across both structured data (live D365 F&O sales, customers, purchase orders from Fabric Lakehouse) and unstructured data (financial policies, sales procedures, compliance guidelines). Every agent interaction is governed with audit logging, permission scoping, and observability.

## Architecture
```
User → Copilot Studio → Azure Function → Orchestrator Agent
                                              ├── StructuredDataAgent (NL-to-SQL → Fabric Lakehouse → D365 F&O data)
                                              ├── KnowledgeAgent (RAG → Azure AI Search → company documents)
                                              ├── GovernanceLayer (audit, permissions, observability)
                                              └── General Knowledge (Azure OpenAI)
```

### Data Flow

1. **D365 F&O** → Fabric Dataflow Gen2 (OData) → **Fabric Lakehouse** (SQL endpoint)
2. **Company Documents** → Chunking + Embeddings → **Azure AI Search** (vector index)
3. **User Query** → Intent Classification → Agent Routing → Plugin Execution → Response

## Tech Stack

| Layer | Technology |
|---|---|
| **Frontend** | Microsoft Copilot Studio |
| **API** | Azure Functions (.NET 8 Isolated Worker) |
| **Orchestration** | Semantic Kernel (C#) |
| **AI Model** | Azure OpenAI (GPT-4o) |
| **Structured Data** | Microsoft Fabric Lakehouse (SQL analytics endpoint) |
| **Data Source** | D365 F&O via OData (Contoso demo data) |
| **Vector Search** | Azure AI Search (Hybrid + Vector) |
| **Embeddings** | Azure OpenAI (text-embedding-3-large) |
| **AI Platform** | Azure AI Foundry |
| **Governance** | Agent 365 patterns (audit, permissions, observability) |

## Project Structure
```
ai-knowledge-hub/
├── src/
│   ├── AIKnowledgeHub.Functions/       # Azure Functions HTTP API + Governance endpoints
│   ├── AIKnowledgeHub.Agents/          # Multi-agent orchestration (Semantic Kernel)
│   ├── AIKnowledgeHub.Plugins/         # SK Plugins (Fabric SQL, Knowledge Search)
│   ├── AIKnowledgeHub.Shared/          # Models, DTOs, GovernanceService
│   └── AIKnowledgeHub.Indexer/         # Document indexing pipeline
├── infra/                               # Bicep / ARM templates
├── docs/                                # Architecture diagram, OpenAPI spec
├── data/                                # Company policy documents
├── .env.example
├── README.md
└── AIKnowledgeHub.sln
```

## Key Features

### Live D365 F&O Data via Fabric
- Fabric Dataflow Gen2 pulls data from D365 F&O OData endpoint
- Data lands in Fabric Lakehouse tables (Customers, Sales Orders, Purchase Orders)
- StructuredDataAgent converts natural language to T-SQL and queries the Lakehouse
- Real Contoso demo data — not mock

### RAG Knowledge Search
- Company documents chunked, embedded, and indexed in Azure AI Search
- KnowledgeAgent performs hybrid search over financial policies, sales procedures, and compliance guidelines
- Responses cite source documents

### Agent 365 Governance
- **Audit Logging** — Every request logged with timestamp, classification, agents invoked, and latency
- **Agent Permissions** — Each agent has defined allowed/denied operations, table access scope, and result limits
- **SQL Safety** — Only SELECT queries allowed, dangerous operations blocked at permission layer
- **Observability API** — GET /api/Governance returns real-time usage report with classification breakdown and agent stats
- **Audit Trail API** — GET /api/AuditLog returns full audit history

### Multi-Agent Architecture
- Orchestrator classifies intent and routes to specialized agents
- Parallel execution when both data and knowledge are needed
- Response synthesis combines multi-agent outputs

## API Endpoints

| Endpoint | Method | Description |
|---|---|---|
| `/api/Chat` | POST | Main chat endpoint — routes to appropriate agents |
| `/api/Governance` | GET | Governance report with usage stats and agent permissions |
| `/api/AuditLog` | GET | Full audit trail of all requests |

## Sample Queries

| Query | Agent Used | Data Source |
|---|---|---|
| "Who are our top 5 customers?" | StructuredDataAgent | Fabric Lakehouse (D365 F&O) |
| "What is our credit control policy?" | KnowledgeAgent | Azure AI Search (RAG) |
| "Show me top POs and what is the approval process?" | Both | Fabric + AI Search |
| "What is Microsoft Fabric?" | General | Azure OpenAI |

## Prerequisites

- .NET 8 SDK
- Azure Subscription with Azure OpenAI, Azure AI Search, Azure Functions
- Microsoft Fabric capacity (trial or paid)
- D365 F&O environment with OData access
- Microsoft Copilot Studio license
- Azure Functions Core Tools v4

## Getting Started

1. Clone the repository
2. Copy `.env.example` and configure `local.settings.json`
3. Set up Fabric Lakehouse and Dataflow Gen2 to pull D365 F&O data
4. Run the document indexer:
```bash
   cd src/AIKnowledgeHub.Indexer
   dotnet run
```
5. Start locally:
```bash
   cd src/AIKnowledgeHub.Functions
   func start
```
6. Test:
```bash
   curl -X POST http://localhost:7071/api/Chat \
     -H "Content-Type: application/json" \
     -d '{"Message": "Who are our top 5 customers?"}'
```

## Author

**Abdullah Agha** — Enterprise Solution Architect & AI Developer
- 12+ years in Microsoft Dynamics 365, Azure Integration, and Enterprise AI
- GitHub: [@abdullahaghaMAF](https://github.com/abdullahaghaMAF)
```