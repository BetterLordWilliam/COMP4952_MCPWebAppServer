using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace MVCClient.Controllers
{
    public class ChatController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IChatClient _chatClient;

        public ChatController(IChatClient chatClient, IConfiguration configuration)
        {
            _configuration = configuration;
            _chatClient = chatClient;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromForm] string prompt)
        {
            if (string.IsNullOrEmpty(prompt))
            {
                ViewData["Response"] = "Please enter a prompt.";
                return View("Index");
            }

            try
            {
                var mcpClient = await McpClientFactory.CreateAsync(
                    new SseClientTransport(
                        new SseClientTransportOptions
                        {
                            Endpoint = new Uri(_configuration?["AI:MCPServerUri"] ?? throw new InvalidOperationException("MCPServiceUri is not configured"))
                        }
                    )
                );

                var tools = await mcpClient.ListToolsAsync();

                var messages = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, "You are a helpful assistant.")
                };

                messages.Add(new(ChatRole.User, prompt));

                StringBuilder result = new StringBuilder();

                await foreach (var update in _chatClient.GetStreamingResponseAsync(
                    messages,
                    new() { Tools = [.. tools] }
                ))
                {
                    result.Append(update);
                }

                ViewData["Response"] = result.ToString();
            }
            catch (Exception ex)
            {
                ViewData["Response"] = $"An error occurred: {ex.Message}";
            }

            return View("Index");
        }
    }
}
