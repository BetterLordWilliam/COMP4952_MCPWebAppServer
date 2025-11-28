using DotNetEnv;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Extensions.AI;
using Azure;

Env.Load("./dev.env");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var endpoint = builder.Configuration["AI:Endpoint"];
var model = builder.Configuration["AI:ModelName"];
var apiKey = Env.GetString("GITHUB_PAT");

builder.Services.AddChatClient(services =>
    new ChatClientBuilder
    (
        (
            !string.IsNullOrEmpty(apiKey)
                ? new AzureOpenAIClient(new Uri(endpoint!), new AzureKeyCredential(apiKey))
                : new AzureOpenAIClient(new Uri(endpoint!), new DefaultAzureCredential())
        )
            .GetChatClient(model)
            .AsIChatClient()
    )
        .UseFunctionInvocation()
        .Build());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
