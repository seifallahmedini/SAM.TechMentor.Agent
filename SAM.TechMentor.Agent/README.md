# TechMentor Agent

An AI agent that answers developer and repository questions using GitHub MCP tools and Azure OpenAI.

## Features

The agent has access to 40+ GitHub tools including:
- **Repository Management**: Search repositories, create repos, fork repos
- **Code Operations**: Get file contents, create/update/delete files, search code
- **Branch & PR Management**: Create branches, create/update/merge pull requests
- **Issue Management**: Read/write issues, add comments, assign Copilot
- **Review Operations**: Request Copilot reviews, add review comments
- **Search Capabilities**: Search code, issues, PRs, users, and repositories

## Configuration

### 1. GitHub Personal Access Token (PAT)

Update `appsettings.json` and replace `your_github_pat_here` with your actual GitHub Personal Access Token:

```json
"GitHubPat": "github_pat_YOUR_TOKEN_HERE"
```

**To create a GitHub PAT:**
1. Go to GitHub Settings → Developer settings → Personal access tokens → Tokens (classic)
2. Click "Generate new token (classic)"
3. Give it a descriptive name (e.g., "TechMentor Agent")
4. Select scopes based on what you need:
   - `repo` - Full control of private repositories
   - `read:org` - Read org and team membership
   - `user` - Read user profile data
5. Click "Generate token" and copy it immediately (you won't see it again!)

### 2. Azure OpenAI Configuration

Update the following in `appsettings.json`:

```json
"Endpoint": "https://your-resource.openai.azure.com/",
"Key": "your_azure_openai_key_here",
"DeploymentName": "your-gpt-4-deployment-name"
```

**To get these values:**
1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to your Azure OpenAI resource
3. Find the endpoint and keys in the "Keys and Endpoint" section
4. Use the deployment name you created for GPT-4

## Running the Application

1. Make sure you've configured both the GitHub PAT and Azure OpenAI credentials
2. Run the application:

```bash
dotnet run
```

3. You'll see initialization output showing the tools being loaded:
```
=== TechMentor Agent Initialization ===
GitHub MCP Endpoint: https://api.githubcopilot.com/mcp/
GitHub PAT configured: True
...
✓ Loaded GitHub tool: search_code
✓ Loaded GitHub tool: create_pull_request
...
Total tools available: 40
=== TechMentor Agent Ready ===
```

4. Start asking questions!

## Example Questions

Try asking the agent questions like:
- "Search for repositories related to machine learning"
- "Get the contents of README.md from microsoft/vscode"
- "List all open issues in the react repository"
- "Search for code using 'async/await' in TypeScript files"
- "Show me the latest releases of the kubernetes/kubernetes repository"
- "Find pull requests with the label 'bug' in my repository"

Type `quit` to exit.

## How It Works

### Authentication Architecture

The application uses reflection to inject Bearer token authentication into the MCP transport:

**McpTransportFactory**: Uses reflection to inject the authenticated HttpClient into the `HttpClientTransport`
- Locates the `_ownedHttpClient` private field in `HttpClientTransport` using reflection
- Injects the Bearer token into the HttpClient's Authorization header
- This approach was necessary because `HttpClientTransport` is sealed and `HttpClientTransportOptions` doesn't expose authentication options

This approach was necessary because:
- `HttpClientTransport` is a sealed class (cannot be inherited)
- `HttpClientTransportOptions` doesn't expose a way to add custom headers or provide a custom HttpClient
- The GitHub Copilot MCP endpoint requires Bearer token authentication

### MCP (Model Context Protocol)

The agent uses the Model Context Protocol to connect to GitHub's MCP server, which provides tools for interacting with GitHub's API through a standardized interface.

## Architecture

```
User Input → TechMentor Agent → Azure OpenAI GPT-4
                ↓
           GitHub MCP Server (40+ tools)
                ↓
           GitHub API
```

The agent orchestrates calls to GitHub's MCP tools based on user questions, processes the results, and generates natural language responses using Azure OpenAI.

## Security Notes

⚠️ **Important Security Practices:**

1. **Never commit credentials to version control**
   - Add `appsettings.json` to `.gitignore`
   - Use environment variables in production
   
2. **Use Azure Key Vault** for production deployments:
   ```bash
   dotnet add package Azure.Extensions.AspNetCore.Configuration.Secrets
   ```

3. **Rotate tokens regularly**
   - GitHub PATs should be rotated periodically
   - Revoke tokens that are no longer needed

4. **Limit PAT scopes** to only what's necessary for your use case

## Troubleshooting

### "401 Unauthorized" Error
- Verify your GitHub PAT is correct and not expired
- Check that the PAT has the required scopes
- Make sure you're using a classic PAT (fine-grained tokens may not work with this endpoint)

### "Unknown host" Error
- Check your internet connection
- Verify the endpoint URL is correct
- Some MCP endpoints may require VPN or special network access

### No Tools Loaded
- Check the console output for specific error messages
- Verify the GitHub MCP endpoint is accessible
- Ensure your GitHub PAT has the correct permissions

## Project Structure

```
SAM.TechMentor.Agent/
├── Program.cs                    # Main entry point and chat interface
├── McpTransportFactory.cs        # Factory for creating authenticated MCP transports
├── appsettings.json              # Configuration file (DO NOT commit with real credentials)
├── README.md                     # This file
└── SAM.TechMentor.Agent.csproj  # Project file
```

## Dependencies

- `Azure.AI.OpenAI` (2.1.0) - Azure OpenAI client
- `Microsoft.Agents.AI` (1.0.0-preview) - AI Agent framework
- `ModelContextProtocol` (0.4.0-preview.3) - MCP client library
- .NET 10.0

## License

This project is for educational and development purposes.
