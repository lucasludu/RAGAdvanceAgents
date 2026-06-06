using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RAGAdvanceAgents.Services
{
    public class NullChatClient : IChatClient
    {
        public void Dispose() { }
        
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> chatMessages, ChatOptions? options = null, System.Threading.CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Cliente de chat no configurado. Verifique appsettings.local.json.");
        }
        
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> chatMessages, ChatOptions? options = null, System.Threading.CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Cliente de chat no configurado. Verifique appsettings.local.json.");
        }
        
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
    }
}
