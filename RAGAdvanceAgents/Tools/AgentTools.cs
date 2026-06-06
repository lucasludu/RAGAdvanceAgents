using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RAGAdvanceAgents.Services;

namespace RAGAdvanceAgents.Tools
{
    public class AgentTools
    {
        private readonly SemanticSearchService _semanticSearch;
        private readonly DatabaseService _databaseService;
        private readonly ILogger<AgentTools> _logger;

        public AgentTools(SemanticSearchService semanticSearch, DatabaseService databaseService, ILogger<AgentTools> logger)
        {
            _semanticSearch = semanticSearch;
            _databaseService = databaseService;
            _logger = logger;
        }

        [Description("Busca semánticamente en la documentación Markdown de arquitectura, manuales del sistema y archivos de código fuente C#. Utiliza esta herramienta cuando necesites saber cómo funciona un flujo de negocio, reglas de negocio escritas en manuales o el código fuente C# de un servicio.")]
        public async Task<string> BuscarDocumentacionYCodigo(
            [Description("La consulta en lenguaje natural para buscar (ej. 'cómo procesar pagos', 'código de OrderService').")] string consulta)
        {
            _logger.LogInformation("⚡ [Agente usando Herramienta] -> BuscarDocumentacionYCodigo(\"{Consulta}\")", consulta);
            var resultado = await _semanticSearch.SearchAsync(consulta);
            return resultado;
        }

        [Description("Obtiene el esquema completo de la base de datos (tablas, columnas, tipos de datos y claves primarias). Utiliza esta herramienta si necesitas saber qué tablas existen, sus nombres, sus columnas o cómo estructurar una consulta SQL.")]
        public string ObtenerEsquemaBaseDatos(
            [Description("Siempre debes enviar el valor 'default' para este parámetro.")] string formato)
        {
            _logger.LogInformation("⚡ [Agente usando Herramienta] -> ObtenerEsquemaBaseDatos()");
            return _databaseService.GetSchema();
        }

        [Description("Ejecuta una consulta SQL SELECT de solo lectura en la base de datos de ejemplo del sistema. Devuelve los resultados estructurados en formato JSON. Solo se permiten sentencias que comiencen con SELECT. Utilízala para consultar registros reales, hacer conteos o validar relaciones.")]
        public string ConsultarBaseDatos(
            [Description("La consulta SQL SELECT válida a ejecutar (ej. 'SELECT * FROM Clientes;').")] string consultaSql)
        {
            _logger.LogInformation("⚡ [Agente usando Herramienta] -> ConsultarBaseDatos(\"{ConsultaSql}\")", consultaSql.Replace("\n", " ").Replace("\r", ""));
            return _databaseService.ExecuteQuery(consultaSql);
        }
    }
}
