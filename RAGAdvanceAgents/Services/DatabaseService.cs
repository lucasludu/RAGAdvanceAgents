using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using RAGAdvanceAgents.Data;

namespace RAGAdvanceAgents.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            _connectionString = SampleSystemDb.GetConnectionString();
        }

        /// <summary>
        /// Obtiene el esquema estructurado de la base de datos (tablas, columnas, tipos).
        /// </summary>
        public string GetSchema()
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();

                var schemaBuilder = new StringBuilder();
                schemaBuilder.AppendLine("Esquema de Base de Datos SQLite (Lectura Segura):");
                schemaBuilder.AppendLine("==============================================");

                // Obtener nombres de las tablas
                var tablesQuery = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';";
                var tables = new List<string>();

                using (var cmd = new SqliteCommand(tablesQuery, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tables.Add(reader.GetString(0));
                    }
                }

                foreach (var table in tables)
                {
                    schemaBuilder.AppendLine($"\nTabla: {table}");
                    schemaBuilder.AppendLine("Columnas:");

                    // Obtener detalles de las columnas
                    var columnsQuery = $"PRAGMA table_info({table});";
                    using var colCmd = new SqliteCommand(columnsQuery, connection);
                    using var colReader = colCmd.ExecuteReader();
                    while (colReader.Read())
                    {
                        var colName = colReader["name"]?.ToString();
                        var colType = colReader["type"]?.ToString();
                        var isPk = colReader["pk"]?.ToString() == "1" ? " (Clave Primaria)" : "";
                        var notNull = colReader["notnull"]?.ToString() == "1" ? " NOT NULL" : "";

                        schemaBuilder.AppendLine($"  - {colName} {colType}{notNull}{isPk}");
                    }
                }

                return schemaBuilder.ToString();
            }
            catch (Exception ex)
            {
                return $"Error al recuperar el esquema de la base de datos: {ex.Message}";
            }
        }

        /// <summary>
        /// Ejecuta una consulta SQL SELECT de solo lectura y devuelve los datos en formato JSON.
        /// </summary>
        public string ExecuteQuery(string sqlQuery)
        {
            if (string.IsNullOrWhiteSpace(sqlQuery))
            {
                return "Error: La consulta SQL proporcionada está vacía.";
            }

            // Validación de seguridad estricta: Solo permitir sentencias SELECT
            string trimmedQuery = sqlQuery.TrimStart();
            if (!trimmedQuery.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                return "Error de Seguridad: Solo se permiten consultas de lectura (SELECT) en la base de datos.";
            }

            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();

                using var cmd = new SqliteCommand(sqlQuery, connection);
                using var reader = cmd.ExecuteReader();

                var results = new List<Dictionary<string, object>>();

                while (reader.Read())
                {
                    var row = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var colName = reader.GetName(i);
                        var colValue = reader.IsDBNull(i) ? null : reader.GetValue(i);
                        row[colName] = colValue ?? "NULL";
                    }
                    results.Add(row);
                }

                if (results.Count == 0)
                {
                    return "Consulta ejecutada correctamente. No se encontraron registros coincidentes.";
                }

                var options = new JsonSerializerOptions { WriteIndented = true };
                return JsonSerializer.Serialize(results, options);
            }
            catch (Exception ex)
            {
                return $"Error al ejecutar la consulta SQL: {ex.Message}";
            }
        }
    }
}
