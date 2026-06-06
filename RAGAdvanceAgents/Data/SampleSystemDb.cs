using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace RAGAdvanceAgents.Data
{
    public static class SampleSystemDb
    {
        private const string DbFileName = "system_database.db";

        public static string GetConnectionString() => $"Data Source={DbFileName}";

        public static void Initialize()
        {
            // Eliminar base de datos existente para asegurar datos frescos limpios
            if (File.Exists(DbFileName))
            {
                File.Delete(DbFileName);
            }

            using var connection = new SqliteConnection(GetConnectionString());
            connection.Open();

            // 1. Crear Tabla Clientes
            var createClientesTable = @"
                CREATE TABLE IF NOT EXISTS Clientes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nombre TEXT NOT NULL,
                    Email TEXT NOT NULL UNIQUE,
                    Estado TEXT NOT NULL, -- Activo, Inactivo
                    Nivel TEXT NOT NULL -- Regular, VIP
                );";
            using (var cmd = new SqliteCommand(createClientesTable, connection)) cmd.ExecuteNonQuery();

            // 2. Crear Tabla Pedidos
            var createPedidosTable = @"
                CREATE TABLE IF NOT EXISTS Pedidos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ClienteId INTEGER NOT NULL,
                    Fecha TEXT NOT NULL,
                    Total REAL NOT NULL,
                    Estado TEXT NOT NULL, -- Pendiente, Pagado, Cancelado, Enviado
                    FOREIGN KEY (ClienteId) REFERENCES Clientes(Id)
                );";
            using (var cmd = new SqliteCommand(createPedidosTable, connection)) cmd.ExecuteNonQuery();

            // 3. Crear Tabla DetallesPedido
            var createDetallesTable = @"
                CREATE TABLE IF NOT EXISTS DetallesPedido (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    PedidoId INTEGER NOT NULL,
                    Producto TEXT NOT NULL,
                    Cantidad INTEGER NOT NULL,
                    PrecioUnitario REAL NOT NULL,
                    FOREIGN KEY (PedidoId) REFERENCES Pedidos(Id)
                );";
            using (var cmd = new SqliteCommand(createDetallesTable, connection)) cmd.ExecuteNonQuery();

            // Sembrar Datos de Prueba
            SembrarDatos(connection);
        }

        private static void SembrarDatos(SqliteConnection connection)
        {
            // Clientes
            var insertarClientes = @"
                INSERT INTO Clientes (Nombre, Email, Estado, Nivel) VALUES 
                ('Juan Pérez', 'juan.perez@email.com', 'Activo', 'Regular'),
                ('María Rodríguez', 'maria.rod@email.com', 'Activo', 'VIP'),
                ('Carlos López', 'carlos.lopez@email.com', 'Inactivo', 'Regular'),
                ('Ana Gómez', 'ana.gomez@email.com', 'Activo', 'VIP');";
            using (var cmd = new SqliteCommand(insertarClientes, connection)) cmd.ExecuteNonQuery();

            // Pedidos
            // Juan Pérez (Id 1) tiene un pedido completado y otro pendiente
            // María Rodríguez (Id 2) tiene un pedido VIP grande pagado
            var insertarPedidos = @"
                INSERT INTO Pedidos (ClienteId, Fecha, Total, Estado) VALUES 
                (1, '2026-06-01 10:30:00', 150.50, 'Pagado'),
                (1, '2026-06-04 15:45:00', 45.00, 'Pendiente'),
                (2, '2026-06-05 09:00:00', 1250.00, 'Pagado'),
                (4, '2026-06-05 11:20:00', 850.00, 'Pendiente');";
            using (var cmd = new SqliteCommand(insertarPedidos, connection)) cmd.ExecuteNonQuery();

            // Detalles de Pedido
            var insertarDetalles = @"
                INSERT INTO DetallesPedido (PedidoId, Producto, Cantidad, PrecioUnitario) VALUES 
                (1, 'Teclado Mecánico', 1, 90.50),
                (1, 'Mouse Gamer', 1, 60.00),
                (2, 'Soporte para Laptop', 1, 45.00),
                (3, 'Laptop Pro 16', 1, 1200.00),
                (3, 'Funda Cuero Laptop', 1, 50.00),
                (4, 'Monitor 4K 27', 1, 800.00),
                (4, 'Cable HDMI 2.1', 2, 25.00);";
            using (var cmd = new SqliteCommand(insertarDetalles, connection)) cmd.ExecuteNonQuery();
        }
    }
}
