using Azure;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using ModelContextProtocol.Client;
using OpenAI.Chat;
using OpenAI;

namespace TechMentorAgent
{
    class Program
    {
        public static async Task Main(string[] args)
        {
            // Load settings from appsettings.json
            var config = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var githubMcpEndpoint = config["McpSettings:GitHubMcpEndpoint"];
            var githubPat = config["McpSettings:GitHubPat"];
            var learnMcpEndpoint = config["McpSettings:MicrosoftLearnMcpEndpoint"];
            var endpoint = config["AzureOpenAI:Endpoint"];
            var apiKey = config["AzureOpenAI:Key"];
            var deploymentName = config["AzureOpenAI:DeploymentName"];

            if (string.IsNullOrWhiteSpace(githubMcpEndpoint))
                throw new ArgumentNullException(nameof(githubMcpEndpoint), "L'endpoint GitHub MCP ne peut pas être nul ou vide.");

            Console.WriteLine("=== TechMentor Agent Initialization ===");
            Console.WriteLine($"GitHub MCP Endpoint: {githubMcpEndpoint}");
            Console.WriteLine($"GitHub PAT configured: {!string.IsNullOrWhiteSpace(githubPat) && githubPat != "your_github_pat_here"}");
            Console.WriteLine($"Learn MCP Endpoint: {learnMcpEndpoint ?? "Not configured"}");
            Console.WriteLine();

            var allTools = new List<McpClientTool>();

            // Connect to GitHub MCP with Bearer token authentication
            try
            {
                Console.WriteLine("Connecting to GitHub MCP...");
                var githubMcpClient = await McpClient.CreateAsync(
                    McpTransportFactory.CreateAuthenticatedTransport(
                        githubMcpEndpoint,
                        githubPat != "your_github_pat_here" ? githubPat : null
                    )
                );

                await foreach (var tool in githubMcpClient.EnumerateToolsAsync())
                {
                    allTools.Add(tool);
                    Console.WriteLine($"  ✓ Loaded GitHub tool: {tool.Name}");
                }
                Console.WriteLine($"GitHub MCP connected successfully. Tools loaded: {allTools.Count}");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Failed to connect to GitHub MCP: {ex.Message}");
                Console.WriteLine("Continuing without GitHub MCP tools...\n");
            }

            // Connect to Microsoft Learn MCP (optional)
            if (!string.IsNullOrWhiteSpace(learnMcpEndpoint))
            {
                try
                {
                    Console.WriteLine("Connecting to Microsoft Learn MCP...");
                    var learnMcpClient = await McpClient.CreateAsync(
                        McpTransportFactory.CreateAuthenticatedTransport(learnMcpEndpoint)
                    );

                    await foreach (var tool in learnMcpClient.EnumerateToolsAsync())
                    {
                        allTools.Add(tool);
                        Console.WriteLine($"  ✓ Loaded Learn tool: {tool.Name}");
                    }
                    Console.WriteLine($"Microsoft Learn MCP connected successfully.");
                    Console.WriteLine();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Could not connect to Microsoft Learn MCP: {ex.Message}");
                    Console.WriteLine("Note: This endpoint may not be publicly available.");
                    Console.WriteLine("Continuing without Microsoft Learn MCP tools...\n");
                }
            }

            if (allTools.Count == 0)
            {
                Console.WriteLine("❌ No MCP tools were loaded. Cannot continue.");
                return;
            }

            // Combine toolsets
            var aiTools = allTools.Cast<AITool>().ToArray();
            Console.WriteLine($"Total tools available: {aiTools.Length}");
            Console.WriteLine();

            var client = new AzureOpenAIClient(new Uri(endpoint!), new AzureKeyCredential(apiKey!));
            ChatClient chatClient = client.GetChatClient(deploymentName);
            AIAgent agent = chatClient.CreateAIAgent(
                instructions: @"You are TechMentor-Agent, an AI assistant that helps developers with GitHub-related tasks and questions.
                    You have access to GitHub MCP tools that can:
                    - Search and read repositories, issues, pull requests, and code
                    - Create and manage branches, files, and pull requests
                    - Work with GitHub issues and reviews
                    - Search for users and repositories

                    Use these tools to provide accurate, helpful responses to developer questions about GitHub repositories, workflows, and code.",
                name: "TechMentor-Agent",
                tools: aiTools
            );

            AgentThread thread = agent.GetNewThread();

            Console.WriteLine("=== TechMentor Agent Ready ===");
            Console.WriteLine("You can ask questions about GitHub repositories, code, issues, pull requests, and more!");
            Console.WriteLine();

            // Console chat interface
            while (true)
            {
                Console.Write("\nAsk TechMentor-Agent (or 'quit'): ");
                var userInput = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(userInput) || userInput.Equals("quit", StringComparison.OrdinalIgnoreCase))
                    break;

                try
                {
                    Console.WriteLine("\n🤔 Thinking...");
                    var response = await agent.RunAsync(userInput, thread);
                    Console.WriteLine($"\n💬 Agent: {response.Text}");
                    //Console.WriteLine($"\n💬 Agent: ");
                    //await foreach (var update in agent.RunStreamingAsync(userInput))
                    //{
                    //    Console.Write(update);
                    //}
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n❌ Error: {ex.Message}");
                }
            }

            Console.WriteLine("\nGoodbye! 👋");
        }
    }
}
