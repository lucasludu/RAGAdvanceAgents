#pragma warning disable OPENAI001

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;
using System;
using System.ClientModel;
using System.Threading.Tasks;
using RAGAdvanceAgents.Data;
using RAGAdvanceAgents.Endpoints;
using RAGAdvanceAgents.Services;
using RAGAdvanceAgents.Tools;

namespace RAGAdvanceAgents
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Configure configuration sources
            builder.Configuration
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);

            // Configure services
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            // Extract configuration settings
            var aiSection = builder.Configuration.GetSection("AI");
            var provider = aiSection["Provider"];
            var apiKey = aiSection["ApiKey"];
            var endpoint = aiSection["Endpoint"];
            var chatModel = aiSection["ChatModelId"] ?? "gpt-4o-mini";
            var embeddingModel = aiSection["EmbeddingModelId"] ?? "text-embedding-3-small";

            bool hasValidConfig = !string.IsNullOrEmpty(endpoint) || (!string.IsNullOrEmpty(apiKey) && apiKey != "YOUR_OPENAI_API_KEY_HERE");

            IChatClient chatClient;
            IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator;

            if (hasValidConfig)
            {
                try
                {
                    // Create OpenAI Client configuration
                    var openAIClientOptions = new OpenAIClientOptions();
                    if (!string.IsNullOrEmpty(endpoint))
                    {
                        openAIClientOptions.Endpoint = new Uri(endpoint);
                    }

                    var credential = new ApiKeyCredential(apiKey ?? string.Empty);
                    var openAIClient = new OpenAIClient(credential, openAIClientOptions);

                    var responsesClient = openAIClient.GetResponsesClient();
                    chatClient = responsesClient.AsIChatClient(chatModel);

                    try
                    {
                        if (!string.IsNullOrEmpty(embeddingModel))
                        {
                            var embeddingClient = openAIClient.GetEmbeddingClient(embeddingModel);
                            embeddingGenerator = embeddingClient.AsIEmbeddingGenerator();
                        }
                        else
                        {
                            embeddingGenerator = new NullEmbeddingGenerator();
                        }
                    }
                    catch (Exception)
                    {
                        embeddingGenerator = new NullEmbeddingGenerator();
                    }
                }
                catch (Exception)
                {
                    chatClient = new NullChatClient();
                    embeddingGenerator = new NullEmbeddingGenerator();
                }
            }
            else
            {
                chatClient = new NullChatClient();
                embeddingGenerator = new NullEmbeddingGenerator();
            }

            builder.Services.AddSingleton(chatClient);
            builder.Services.AddSingleton(embeddingGenerator);
            builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddSingleton<SemanticSearchService>();
            builder.Services.AddTransient<AgentTools>();

            var app = builder.Build();

            // Configure middleware
            app.UseCors();
            app.UseDefaultFiles();
            app.UseStaticFiles();

            // Initialize Database and Semantic Search Index
            SampleSystemDb.Initialize();
            var semanticSearchService = app.Services.GetRequiredService<SemanticSearchService>();
            await semanticSearchService.InitializeAsync();

            // Map Chat API Endpoints
            app.MapChatEndpoints();

            Console.WriteLine("----------------------------------------------------------------");
            Console.WriteLine("🚀 Servidor Web del Agente RAG Avanzado Iniciado.");
            Console.WriteLine("   Visita: http://localhost:5000 (o el puerto configurado)");
            Console.WriteLine("----------------------------------------------------------------");

            await app.RunAsync();
        }
    }
}
