# RAG Advance Agents 🤖

Un asistente técnico virtual avanzado impulsado por Inteligencia Artificial (LLM) y construido sobre **.NET 10**. Este agente utiliza la arquitectura **RAG (Retrieval-Augmented Generation)** y **Llamadas a Herramientas (Tool Calling)** para interactuar de forma autónoma con bases de datos y documentación interna del sistema, brindando respuestas precisas y basadas en el contexto de tu propio código.

## 🎯 Objetivos del Proyecto

- **Asistencia Técnica Autónoma:** Responder preguntas complejas sobre la arquitectura del software, flujos de negocio y código fuente leyendo los manuales en Markdown y los archivos C# locales.
- **Interacción con Bases de Datos:** Capacidad para extraer esquemas de bases de datos de producción (SQLite) en tiempo real y ejecutar consultas seguras (`SELECT`) para responder dudas sobre datos y clientes.
- **Generación Visual:** Generar dinámicamente Diagramas de Entidad-Relación (ER) y de Arquitectura directamente en el chat utilizando sintaxis de **Mermaid.js**.
- **Interfaz Premium:** Proveer una consola web interactiva en Vanilla JS/CSS con modo oscuro, visor de ejecución de herramientas en tiempo real y renderizado fluido de Markdown y código.

## 🚀 Tecnologías Utilizadas

- **Backend:** C#, .NET 10, Minimal APIs.
- **IA y Orquestación:** `Microsoft.Extensions.AI`, Groq API (Llama 3.3).
- **RAG & Búsqueda:** Búsqueda semántica híbrida (Coseno Vectorial + Fallback de palabras clave).
- **Base de Datos:** SQLite (`Microsoft.Data.Sqlite`).
- **Frontend:** HTML5, CSS3, JavaScript (Vanilla), `marked.js` para parsing, `highlight.js` para sintaxis, y `mermaid.js` para diagramas.

## 🗺️ Diagrama de Flujo del Agente

A continuación se ilustra cómo interactúa el sistema cada vez que un usuario hace una pregunta:

```mermaid
sequenceDiagram
    actor Usuario
    participant UI as Interfaz Web (JS)
    participant API as .NET ChatEndpoint
    participant LLM as Modelo IA (Groq/Llama)
    participant Tools as Herramientas (AgentTools)
    participant DB as SQLite DB
    participant RAG as Búsqueda Semántica

    Usuario->>UI: Envía una consulta técnica
    UI->>API: POST /api/chat
    API->>LLM: Inyecta historial y herramientas disponibles
    
    rect rgb(30, 30, 40)
        note right of LLM: Fase de Razonamiento
        LLM-->>API: Decide usar una herramienta (Ej: BuscarDocs)
        API->>Tools: Llama a BuscarDocumentacionYCodigo()
        Tools->>RAG: Busca en vectores / texto
        RAG-->>Tools: Devuelve fragmentos de código
        Tools-->>API: Resultado de la herramienta
        API->>LLM: Inyecta resultado al contexto
    end
    
    LLM-->>API: Respuesta final en Markdown + Mermaid
    API-->>UI: Devuelve JSON con respuesta
    UI->>Usuario: Renderiza Markdown y dibuja el Diagrama ER
```

## ⚙️ Instalación y Uso

1. **Clonar el repositorio:**
   ```bash
   git clone https://github.com/lucasludu/RAGAdvanceAgents.git
   cd RAGAdvanceAgents/RAGAdvanceAgents
   ```
2. **Configurar Credenciales:**
   Crea o modifica el archivo `appsettings.local.json` en la raíz del proyecto para incluir tu API Key:
   ```json
   {
     "AI": {
       "ApiKey": "gsk_TU_API_KEY",
       "Endpoint": "https://api.groq.com/openai/v1/",
       "ChatModelId": "llama-3.3-70b-versatile"
     }
   }
   ```
3. **Ejecutar el servidor:**
   ```bash
   dotnet run
   ```
4. **Abrir la consola web:**
   Ingresa a `http://localhost:5000` (o el puerto que asigne tu consola) y comienza a chatear.

---
*Desarrollado con pasión para llevar la inteligencia artificial al corazón del código.*
