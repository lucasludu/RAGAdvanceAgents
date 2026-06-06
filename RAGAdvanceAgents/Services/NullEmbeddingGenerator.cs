using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RAGAdvanceAgents.Services
{
    public class NullEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
    {
        public void Dispose() { }
        
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, 
            EmbeddingGenerationOptions? options = null, 
            System.Threading.CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("Generador de embeddings no disponible.");
        }
        
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
    }
}
