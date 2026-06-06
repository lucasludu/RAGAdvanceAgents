using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;

namespace RAGAdvanceAgents.Services
{
    public class DocumentChunk
    {
        public string SourceFile { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public float[] Embedding { get; set; } = Array.Empty<float>();
        public string Category { get; set; } = string.Empty; // "Documentacion" o "Codigo"
    }

    public class SemanticSearchService
    {
        private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;
        private readonly List<DocumentChunk> _chunks = new();

        public SemanticSearchService(IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
        {
            _embeddingGenerator = embeddingGenerator;
        }

        /// <summary>
        /// Inicializa el índice leyendo la documentación y el código fuente, dividiéndolos en fragmentos y generando embeddings.
        /// </summary>
        public async Task InitializeAsync()
        {
            _chunks.Clear();

            string baseDir = AppContext.BaseDirectory;
            // Buscar la raíz del proyecto para leer SampleSystem
            string projectDir = FindProjectDirectory(baseDir);

            if (string.IsNullOrEmpty(projectDir))
            {
                Console.WriteLine("[SemanticSearchService] Advertencia: No se encontró la carpeta SampleSystem. Búsqueda semántica vacía.");
                return;
            }

            string docsPath = Path.Combine(projectDir, "SampleSystem", "Docs");
            string codePath = Path.Combine(projectDir, "SampleSystem", "Code");

            // 1. Indexar Documentación (Markdown)
            if (Directory.Exists(docsPath))
            {
                var markdownFiles = Directory.GetFiles(docsPath, "*.md");
                foreach (var file in markdownFiles)
                {
                    string content = await File.ReadAllTextAsync(file);
                    var fileChunks = SplitIntoChunks(content, chunkSize: 600, overlap: 100);
                    foreach (var chunkText in fileChunks)
                    {
                        _chunks.Add(new DocumentChunk
                        {
                            SourceFile = Path.GetFileName(file),
                            Content = chunkText,
                            Category = "Documentacion"
                        });
                    }
                }
            }

            // 2. Indexar Código Fuente (C#)
            if (Directory.Exists(codePath))
            {
                var codeFiles = Directory.GetFiles(codePath, "*.cs");
                foreach (var file in codeFiles)
                {
                    string content = await File.ReadAllTextAsync(file);
                    // Los archivos de código los dividimos de manera más simple o los dejamos completos si son pequeños
                    // Como son archivos pequeños de ejemplo (<100 líneas), los indexaremos completos o por métodos principales
                    _chunks.Add(new DocumentChunk
                    {
                        SourceFile = Path.GetFileName(file),
                        Content = content,
                        Category = "Codigo"
                    });
                }
            }

            // 3. Generar Embeddings para todos los fragmentos
            Console.WriteLine($"[SemanticSearchService] Generando embeddings para {_chunks.Count} fragmentos...");
            
            // Procesar en lotes o uno por uno
            foreach (var chunk in _chunks)
            {
                try
                {
                    var response = await _embeddingGenerator.GenerateAsync(new[] { chunk.Content });
                    var embedding = response.FirstOrDefault();
                    if (embedding != null)
                    {
                        chunk.Embedding = embedding.Vector.ToArray();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[SemanticSearchService] Error al generar embedding para {chunk.SourceFile}: {ex.Message}");
                    chunk.Embedding = Array.Empty<float>();
                }
            }

            Console.WriteLine("[SemanticSearchService] Indexación semántica completada con éxito.");
        }

        /// <summary>
        /// Busca fragmentos relevantes utilizando similitud de coseno, con fallback a coincidencia de texto si los embeddings no están disponibles.
        /// </summary>
        public async Task<string> SearchAsync(string query, int limit = 3)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return "Consulta vacía.";
            }

            if (!_chunks.Any())
            {
                return "Índice semántico vacío o no inicializado.";
            }

            bool indexHasEmbeddings = _chunks.Any(c => c.Embedding != null && c.Embedding.Length > 0);
            float[]? queryEmbedding = null;

            if (indexHasEmbeddings)
            {
                try
                {
                    // Generar embedding para la consulta
                    var queryResponse = await _embeddingGenerator.GenerateAsync(new[] { query });
                    queryEmbedding = queryResponse.FirstOrDefault()?.Vector.ToArray();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[SemanticSearchService] Advertencia: No se pudo generar embedding para la consulta. Se usará búsqueda por palabras clave. Detalle: {ex.Message}");
                }
            }

            if (queryEmbedding != null)
            {
                // Búsqueda Semántica Vectorial (Coseno)
                var scoredChunks = _chunks
                    .Where(c => c.Embedding != null && c.Embedding.Length > 0)
                    .Select(c => new
                    {
                        Chunk = c,
                        Similarity = CosineSimilarity(queryEmbedding, c.Embedding)
                    })
                    .OrderByDescending(x => x.Similarity)
                    .Take(limit)
                    .ToList();

                return FormatResults(query, scoredChunks.Select(x => (x.Chunk, x.Similarity)));
            }
            else
            {
                // Fallback: Búsqueda por coincidencia de palabras clave (Score simple)
                var queryWords = query.ToLower()
                    .Split(new[] { ' ', ',', '.', ';', '?', '!', '¿', '¡', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(w => w.Length > 3) // Omitir artículos/conectores muy cortos
                    .Distinct()
                    .ToList();

                var scoredChunks = _chunks
                    .Select(c =>
                    {
                        double score = 0;
                        string contentLower = c.Content.ToLower();
                        foreach (var word in queryWords)
                        {
                            if (contentLower.Contains(word))
                            {
                                score += 1.0;
                            }
                        }
                        // Relevancia ponderada por coincidencia
                        float finalScore = queryWords.Any() ? (float)(score / queryWords.Count) : 0f;
                        return new { Chunk = c, Score = finalScore };
                    })
                    .Where(x => x.Score > 0)
                    .OrderByDescending(x => x.Score)
                    .Take(limit)
                    .ToList();

                if (!scoredChunks.Any())
                {
                    // Si no hubo coincidencia con palabras >3 caracteres, usar coincidencias simples de los primeros resultados
                    scoredChunks = _chunks.Take(limit).Select(c => new { Chunk = c, Score = 0.05f }).ToList();
                }

                return FormatResults(query + " (Búsqueda por palabras clave - Fallback)", scoredChunks.Select(x => (x.Chunk, x.Score)));
            }
        }

        private string FormatResults(string query, IEnumerable<(DocumentChunk Chunk, float Score)> results)
        {
            var resultBuilder = new System.Text.StringBuilder();
            resultBuilder.AppendLine($"Resultados de Búsqueda para: '{query}'");
            resultBuilder.AppendLine("=================================================");

            foreach (var item in results)
            {
                resultBuilder.AppendLine($"\n[Origen: {item.Chunk.SourceFile}] [Categoría: {item.Chunk.Category}] (Relevancia: {item.Score:P2})");
                resultBuilder.AppendLine(new string('-', 50));
                resultBuilder.AppendLine(item.Chunk.Content);
                resultBuilder.AppendLine(new string('=', 50));
            }

            return resultBuilder.ToString();
        }

        private static float CosineSimilarity(float[] vectorA, float[] vectorB)
        {
            if (vectorA.Length != vectorB.Length) return 0f;

            double dotProduct = 0;
            double normA = 0;
            double normB = 0;

            for (int i = 0; i < vectorA.Length; i++)
            {
                dotProduct += vectorA[i] * vectorB[i];
                normA += vectorA[i] * vectorA[i];
                normB += vectorB[i] * vectorB[i];
            }

            if (normA == 0 || normB == 0) return 0f;

            return (float)(dotProduct / (Math.Sqrt(normA) * Math.Sqrt(normB)));
        }

        private static List<string> SplitIntoChunks(string text, int chunkSize, int overlap)
        {
            var chunks = new List<string>();
            if (string.IsNullOrEmpty(text)) return chunks;

            int index = 0;
            while (index < text.Length)
            {
                int length = Math.Min(chunkSize, text.Length - index);
                chunks.Add(text.Substring(index, length));
                
                index += chunkSize - overlap;
                if (index >= text.Length || chunkSize - overlap <= 0)
                {
                    break;
                }
            }

            return chunks;
        }

        private static string FindProjectDirectory(string startDir)
        {
            var dir = new DirectoryInfo(startDir);
            while (dir != null)
            {
                if (dir.GetFiles("*.sln").Any())
                {
                    // Estamos en la raíz de la solución, buscar el directorio del proyecto
                    string projectPath = Path.Combine(dir.FullName, "RAGAdvanceAgents");
                    if (Directory.Exists(projectPath))
                    {
                        return projectPath;
                    }
                    return dir.FullName;
                }
                dir = dir.Parent;
            }
            return string.Empty;
        }
    }
}
