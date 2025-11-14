using ModelContextProtocol.Client;
using System.Reflection;
using System.Net.Http.Headers;

namespace TechMentorAgent
{
    /// <summary>
    /// Factory for creating authenticated MCP transports
    /// </summary>
    public static class McpTransportFactory
    {
        public static IClientTransport CreateAuthenticatedTransport(string endpoint, string? bearerToken = null)
        {
            // Create options with the endpoint
            var options = new HttpClientTransportOptions
            {
                Endpoint = new Uri(endpoint)
            };

            // Create the transport
            var transport = new HttpClientTransport(options);

            // If we have a bearer token, inject it into the HttpClient
            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                try
                {
                    // Access the internal HttpClient field and add the Bearer token
                    var httpClientField = typeof(HttpClientTransport).GetField("_ownedHttpClient",
                        BindingFlags.NonPublic | BindingFlags.Instance);

                    if (httpClientField != null)
                    {
                        var httpClient = httpClientField.GetValue(transport) as HttpClient;
                        if (httpClient != null)
                        {
                            httpClient.DefaultRequestHeaders.Authorization =
                                new AuthenticationHeaderValue("Bearer", bearerToken);
                        }
                    }
                    else
                    {
                        Console.WriteLine("?? Warning: Could not find HttpClient field for authentication injection.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"?? Warning: Error during authentication injection: {ex.Message}");
                }
            }

            return transport;
        }
    }
}
