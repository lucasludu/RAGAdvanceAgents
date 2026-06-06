using System.Collections.Generic;

namespace RAGAdvanceAgents.DTOs
{
    public class ChatRequest
    {
        public List<ChatMessageDto> Messages { get; set; } = new();
    }
}
