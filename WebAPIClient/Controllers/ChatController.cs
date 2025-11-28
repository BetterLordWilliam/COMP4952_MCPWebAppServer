using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Text;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace WebAPIClient.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly ILogger<ChatController> _logger;
        private readonly IChatClient _chatClient;

        private readonly IConfiguration? _configuration;
        public ChatController(
            ILogger<ChatController> logger,
            IChatClient chatClient,
            IConfiguration configuration
        ) {
            _logger = logger;
            _chatClient = chatClient;
            _configuration = configuration;
        }

        [HttpPost(Name = "Chat")]
        public async Task<string> Chat([FromBody] string message) {
            var mcpClient = await McpClientFactory.CreateAsync(
            new SseClientTransport(
                new SseClientTransportOptions {
                    Endpoint = new Uri(_configuration?["AI:MCPServerUri"] ?? throw new InvalidOperationException("MCPServiceUri is not configured"))
                }
            )
            );
            var tools = await mcpClient.ListToolsAsync();

            var messages = new List<ChatMessage> {
            new ChatMessage(ChatRole.System, "You are a helpful assistant.")
            };
            messages.Add(new(ChatRole.User, message));

            List<ChatResponseUpdate> updates = [];
            StringBuilder result = new StringBuilder();

            await foreach (var update in _chatClient.GetStreamingResponseAsync(
            messages,
            new() { Tools = [.. tools] }
            )) {
            result.Append(update);
            updates.Add(update);
            }
            
            messages.AddMessages(updates);
            return result.ToString();
        }
    }
}
