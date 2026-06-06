// Local state management
let conversationHistory = [];

// DOM Elements
const chatHistoryContainer = document.getElementById('chat-history-container');
const chatForm = document.getElementById('chat-form');
const chatInput = document.getElementById('chat-input');
const sendBtn = document.getElementById('send-btn');
const toolsLogContainer = document.getElementById('tools-log-container');

// Metadata elements
const systemStatusText = document.getElementById('system-status-text');
const chatModelName = document.getElementById('chat-model-name');
const embeddingModelName = document.getElementById('embedding-model-name');
const endpointUrl = document.getElementById('endpoint-url');

// Initialize Mermaid
mermaid.initialize({
    startOnLoad: false,
    theme: 'dark',
    securityLevel: 'loose',
    logLevel: 'error'
});

// Configure marked options
const renderer = new marked.Renderer();
const originalCodeRenderer = renderer.code;
renderer.code = function (tokenOrCode, lang, escaped) {
    let codeText = '';
    let language = '';

    if (typeof tokenOrCode === 'object' && tokenOrCode !== null) {
        // marked >= 12 passes a token object
        codeText = tokenOrCode.text || '';
        language = tokenOrCode.lang || '';
    } else {
        // older marked versions
        codeText = tokenOrCode || '';
        language = lang || '';
    }

    const cleanLang = language.trim().toLowerCase();
    const cleanCode = codeText.trim();

    const isMermaid = cleanLang === 'mermaid' ||
        ['erdiagram', 'graph', 'sequencediagram', 'flowchart', 'statediagram', 'classdiagram', 'gantt', 'pie', 'gitgraph', 'journey', 'c4context'].includes(cleanLang) ||
        cleanCode.startsWith('erDiagram') ||
        cleanCode.startsWith('graph ') ||
        cleanCode.startsWith('flowchart ') ||
        cleanCode.startsWith('sequenceDiagram');

    if (isMermaid) {
        return `<pre class="mermaid">${escapeHtml(codeText)}</pre>`;
    }
    return originalCodeRenderer.apply(this, arguments);
};

marked.setOptions({
    renderer: renderer,
    highlight: function (code, lang) {
        const language = hljs.getLanguage(lang) ? lang : 'plaintext';
        return hljs.highlight(code, { language }).value;
    },
    langPrefix: 'hljs language-'
});

// Initial Setup
document.addEventListener('DOMContentLoaded', () => {
    // Initialize Lucide Icons
    lucide.createIcons();

    // Auto-resize textarea
    chatInput.addEventListener('input', () => {
        chatInput.style.height = 'auto';
        chatInput.style.height = (chatInput.scrollHeight - 10) + 'px';
    });

    // Fetch System Configuration Status
    fetchSystemStatus();

    // Chat submit listener
    chatForm.addEventListener('submit', (e) => {
        e.preventDefault();
        sendMessage();
    });

    // Press Enter to submit (Shift+Enter for newline)
    chatInput.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            chatForm.dispatchEvent(new Event('submit'));
        }
    });
});

// Fetch API Status
async function fetchSystemStatus() {
    try {
        const response = await fetch('/api/status');
        if (!response.ok) throw new Error('Network response error');
        const data = await response.json();

        systemStatusText.textContent = data.hasValidConfig ? 'Agente Activo y Conectado' : 'Configuración Requerida';
        const dot = document.querySelector('.status-dot');
        if (data.hasValidConfig) {
            dot.className = 'status-dot green';
        } else {
            dot.className = 'status-dot red';
            systemStatusText.textContent = 'Configuración Requerida (appsettings.local.json)';
        }

        chatModelName.textContent = data.chatModel;
        embeddingModelName.textContent = data.embeddingModel;
        endpointUrl.textContent = data.endpoint;
    } catch (error) {
        console.error('Error fetching system status:', error);
        systemStatusText.textContent = 'Servidor Desconectado';
        document.querySelector('.status-dot').className = 'status-dot red';
    }
}

// Send user message
async function sendMessage() {
    const text = chatInput.value.trim();
    if (!text) return;

    // Clear input
    chatInput.value = '';
    chatInput.style.height = 'auto';
    chatInput.blur();

    // Append user message to UI and history
    appendMessage('user', text);
    conversationHistory.push({ role: 'user', content: text });

    // Show typing bubble
    const typingBubble = showTypingIndicator();
    scrollToBottom();

    try {
        const response = await fetch('/api/chat', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ messages: conversationHistory })
        });

        // Remove typing indicator
        typingBubble.remove();

        if (!response.ok) {
            const errData = await response.json();
            throw new Error(errData.error || 'Error al comunicarse con el agente');
        }

        const data = await response.json();

        // Render assistant response
        appendMessage('assistant', data.response);
        conversationHistory.push({ role: 'assistant', content: data.response });

        // Log tools execution
        if (data.toolCalls && data.toolCalls.length > 0) {
            // Remove empty logs placeholder if present
            const emptyState = toolsLogContainer.querySelector('.empty-logs-state');
            if (emptyState) emptyState.remove();

            data.toolCalls.forEach(tool => {
                appendToolLog(tool);
            });
        }

        scrollToBottom();
    } catch (error) {
        if (typingBubble) typingBubble.remove();
        appendMessage('assistant', `⚠️ **Error:** ${error.message}. Por favor verifica la conexión con el servidor y la configuración.`);
        scrollToBottom();
    }
}

// Helper: Append chat bubble to history
function appendMessage(role, content) {
    const messageDiv = document.createElement('div');
    messageDiv.className = `message ${role}-message`;

    const avatarDiv = document.createElement('div');
    avatarDiv.className = 'message-avatar';
    avatarDiv.textContent = role === 'user' ? '👤' : '🤖';

    const contentDiv = document.createElement('div');
    contentDiv.className = 'message-content';

    // Render Markdown for both assistant and user (formatted user input too if necessary)
    if (role === 'assistant') {
        contentDiv.innerHTML = marked.parse(content);

        // Apply syntax highlighting to non-mermaid blocks
        contentDiv.querySelectorAll('pre code').forEach((block) => {
            hljs.highlightElement(block);
        });

        // Render mermaid diagrams if any are present
        if (contentDiv.querySelector('.mermaid')) {
            try {
                mermaid.init(undefined, contentDiv.querySelectorAll('.mermaid'));
            } catch (err) {
                console.error("Error rendering mermaid diagram:", err);
            }
        }
    } else {
        contentDiv.textContent = content;
    }

    messageDiv.appendChild(avatarDiv);
    messageDiv.appendChild(contentDiv);
    chatHistoryContainer.appendChild(messageDiv);

    scrollToBottom();
}

// Helper: Append tool execution card
function appendToolLog(tool) {
    const card = document.createElement('div');
    card.className = 'tool-card';

    // Select icon and label based on tool name
    let icon = '🔧';
    if (tool.name.includes('Buscar')) icon = '🔍';
    if (tool.name.includes('ObtenerEsquema')) icon = '📋';
    if (tool.name.includes('Consultar')) icon = '🗄️';

    card.innerHTML = `
        <div class="tool-card-header">
            <div class="tool-name-container">
                <span class="tool-icon">${icon}</span>
                <span class="tool-title">${tool.name}</span>
            </div>
            <span class="tool-badge">Ejecutado</span>
        </div>
        <div class="tool-args">${tool.arguments}</div>
        <button class="tool-result-toggle" onclick="toggleToolResult(this)">
            <i data-lucide="chevron-right" class="icon-inline"></i> Ver resultado de herramienta
        </button>
        <div class="tool-result-content">${escapeHtml(tool.result || 'Ejecutado correctamente sin respuesta.')}</div>
    `;

    toolsLogContainer.appendChild(card);
    // Refresh newly added icons
    lucide.createIcons();

    // Scroll tools container to bottom
    toolsLogContainer.scrollTop = toolsLogContainer.scrollHeight;
}

// Suggestion chip helper
function useSuggestion(text) {
    chatInput.value = text;
    chatInput.style.height = 'auto';
    chatInput.style.height = (chatInput.scrollHeight - 10) + 'px';
    chatInput.focus();
}

// Clear tool logs timeline
function clearToolLogs() {
    toolsLogContainer.innerHTML = `
        <div class="empty-logs-state">
            <i data-lucide="activity"></i>
            <p>Las llamadas a herramientas (plugins) que realice el Agente aparecerán aquí en tiempo real.</p>
        </div>
    `;
    lucide.createIcons();
}

// Toggle tool result output visibility
function toggleToolResult(button) {
    const content = button.nextElementSibling;
    const icon = button.querySelector('[data-lucide]');
    const isExpanded = content.classList.toggle('expanded');

    if (isExpanded) {
        button.innerHTML = `<i data-lucide="chevron-down" class="icon-inline"></i> Ocultar resultado de herramienta`;
    } else {
        button.innerHTML = `<i data-lucide="chevron-right" class="icon-inline"></i> Ver resultado de herramienta`;
    }
    lucide.createIcons();
}

// Show typing bouncing dots bubble
function showTypingIndicator() {
    const bubble = document.createElement('div');
    bubble.className = 'message assistant-message typing-bubble';

    bubble.innerHTML = `
        <div class="message-avatar">🤖</div>
        <div class="message-content">
            <div class="typing-indicator">
                <div class="typing-dot"></div>
                <div class="typing-dot"></div>
                <div class="typing-dot"></div>
            </div>
        </div>
    `;

    chatHistoryContainer.appendChild(bubble);
    return bubble;
}

// Helper: Scroll chat history to bottom
function scrollToBottom() {
    chatHistoryContainer.scrollTop = chatHistoryContainer.scrollHeight;
}

// Escape html helper to prevent code rendering issues
function escapeHtml(text) {
    return text
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#039;");
}
