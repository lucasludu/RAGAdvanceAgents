using System.Collections.Generic;

namespace RAGAdvanceAgents.DTOs
{
    public class ChatResponseDto
    {
        public string Response { get; set; } = string.Empty;
        public List<ExecutedToolDto> ToolCalls { get; set; } = new();
    }
}
