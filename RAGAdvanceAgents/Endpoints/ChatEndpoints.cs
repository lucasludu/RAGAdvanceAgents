using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using RAGAdvanceAgents.DTOs;
using RAGAdvanceAgents.Services;
using RAGAdvanceAgents.Tools;

namespace RAGAdvanceAgents.Endpoints
{
    public static class ChatEndpoints
    {
        public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/status", (IConfiguration configuration) =>
            {
                var aiSection = configuration.GetSection("AI");
                var apiKey = aiSection["ApiKey"];
                var endpoint = aiSection["Endpoint"];
                var chatModel = aiSection["ChatModelId"] ?? "gpt-4o-mini";
                var embeddingModel = aiSection["EmbeddingModelId"] ?? "text-embedding-3-small";

                bool hasValidConfig = !string.IsNullOrEmpty(endpoint) || (!string.IsNullOrEmpty(apiKey) && apiKey != "YOUR_OPENAI_API_KEY_HERE");

                return Results.Ok(new
                {
                    HasValidConfig = hasValidConfig,
                    Endpoint = endpoint ?? "OpenAI Oficial",
                    ChatModel = chatModel,
                    EmbeddingModel = embeddingModel,
                    Status = hasValidConfig ? "Ready" : "Configuration Required"
                });
            });

            endpoints.MapPost("/api/chat", async (
                ChatRequest request, 
                IChatClient chat, 
                AgentTools agentTools,
                IConfiguration configuration) =>
            {
                var aiSection = configuration.GetSection("AI");
                var apiKey = aiSection["ApiKey"];
                var endpoint = aiSection["Endpoint"];
                bool hasValidConfig = !string.IsNullOrEmpty(endpoint) || (!string.IsNullOrEmpty(apiKey) && apiKey != "YOUR_OPENAI_API_KEY_HERE");

                if (!hasValidConfig)
                {
                    return Results.BadRequest(new { Error = "La configuración de IA no es válida. Configure appsettings.local.json o appsettings.json" });
                }

                // Extract tools annotations from DI-provided agentTools instance
                var functions = agentTools.GetType().GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                    .Where(m => m.GetCustomAttributes(typeof(DescriptionAttribute), true).Any())
                    .Select(m => (AITool)AIFunctionFactory.Create(m, agentTools))
                    .ToList();

                var chatOptions = new ChatOptions { Tools = functions };

                // Build client with automatic function calling
                IChatClient clientWithTools = new ChatClientBuilder(chat)
                    .UseFunctionInvocation()
                    .Build();

                var chatHistory = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, 
                        "Eres un arquitecto de software virtual de la empresa y un asistente técnico experto en nuestro sistema de pedidos.\n" +
                        "Tienes acceso a tres herramientas clave:\n" +
                        "1. BuscarDocumentacionYCodigo: Busca semánticamente en manuales de arquitectura y código fuente C#.\n" +
                        "2. ObtenerEsquemaBaseDatos: Obtiene la estructura de tablas y columnas de la base de datos de producción.\n" +
                        "3. ConsultarBaseDatos: Ejecuta sentencias SQL SELECT seguras sobre la base de datos.\n\n" +
                        "Instrucciones de comportamiento:\n" +
                        "- Para preguntas sobre bases de datos o datos de clientes/pedidos, SIEMPRE obtén primero el esquema y luego haz la consulta SQL para dar la respuesta exacta.\n" +
                        "- Para preguntas sobre reglas de negocio, flujos o código C#, busca en la documentación y código.\n" +
                        "- Cruza la información si el usuario te hace una consulta compleja (ej: código + base de datos + docs).\n" +
                        "- Responde siempre de forma rigurosa y menciona de qué tablas, archivos C# o manuales Markdown recuperaste la información.\n" +
                        "- Escribe siempre tus respuestas en formato Markdown bien estructurado, usando negritas, listas, tablas y código cuando sea necesario. No utilices markup de Spectre.Console (como [green] o [bold]) en tu respuesta. Responde en español.\n" +
                        "- Si el usuario te pide un diagrama (como un diagrama ER o de arquitectura), SIEMPRE generá el diagrama usando sintaxis de código Markdown para Mermaid.js (ej: ```mermaid ... ```).\n" +
                        "- IMPORTANTE MERMAID: Al crear diagramas Mermaid (especialmente erDiagram), NO uses tildes, eñes, espacios ni caracteres especiales en los nombres de las entidades o relaciones. Usa nombres en inglés o CamelCase estricto, o el diagrama fallará con Syntax Error.\n" +
                        "- IMPORTANTE: Si vas a usar una herramienta, haz la llamada a la herramienta de forma directa sin escribir NINGÚN texto adicional antes o después. No mezcles texto y herramientas.\n" +
                        "- REGLA ESTRICTA DE BUCLE: Si el usuario pregunta por temas completamente ajenos a la empresa (ej. cómo hacer un sistema nuevo o una ferretería), NO uses herramientas. Responde directamente con tu conocimiento general.\n" +
                        "- REGLA ESTRICTA DE FALLO: Si usaste una herramienta y no encontraste la información, NO la vuelvas a llamar. Responde inmediatamente al usuario indicando que no tienes esos datos en el sistema.")
                };

                foreach (var msg in request.Messages)
                {
                    ChatRole role = msg.Role.ToLower() switch
                    {
                        "user" => ChatRole.User,
                        "assistant" => ChatRole.Assistant,
                        "system" => ChatRole.System,
                        "tool" => ChatRole.Tool,
                        _ => ChatRole.User
                    };
                    chatHistory.Add(new ChatMessage(role, msg.Content));
                }

                try
                {
                    var response = await clientWithTools.GetResponseAsync(chatHistory, chatOptions);

                    var toolCallsMap = new Dictionary<string, ExecutedToolDto>();
                    foreach (var message in response.Messages)
                    {
                        if (message.Role == ChatRole.Assistant)
                        {
                            foreach (var content in message.Contents)
                            {
                                if (content is FunctionCallContent functionCall && !string.IsNullOrEmpty(functionCall.CallId))
                                {
                                    toolCallsMap[functionCall.CallId] = new ExecutedToolDto
                                    {
                                        Name = functionCall.Name,
                                        Arguments = JsonSerializer.Serialize(functionCall.Arguments)
                                    };
                                }
                            }
                        }
                        else if (message.Role == ChatRole.Tool)
                        {
                            foreach (var content in message.Contents)
                            {
                                if (content is FunctionResultContent functionResult && !string.IsNullOrEmpty(functionResult.CallId))
                                {
                                    if (toolCallsMap.TryGetValue(functionResult.CallId, out var dto))
                                    {
                                        dto.Result = functionResult.Result?.ToString() ?? string.Empty;
                                    }
                                }
                            }
                        }
                    }

                    return Results.Ok(new ChatResponseDto
                    {
                        Response = response.Text ?? "No se generó respuesta.",
                        ToolCalls = toolCallsMap.Values.ToList()
                    });
                }
                catch (Exception ex)
                {
                    return Results.Json(new { Error = $"Error al procesar con el LLM: {ex.Message}" }, statusCode: 500);
                }
            });

            return endpoints;
        }
    }
}
