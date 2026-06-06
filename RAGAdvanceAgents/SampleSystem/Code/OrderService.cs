using System;
using System.Threading.Tasks;

namespace RAGAdvanceAgents.SampleSystem.Code
{
    public class OrderService
    {
        private readonly PaymentGateway _paymentGateway;

        public OrderService(PaymentGateway paymentGateway)
        {
            _paymentGateway = paymentGateway;
        }

        /// <summary>
        /// Crea un nuevo pedido para un cliente validando reglas de negocio, aplicando descuentos VIP e interactuando con la pasarela de pagos.
        /// </summary>
        public async Task<OrderResult> CreateOrderAsync(int clienteId, string clienteNivel, string clienteEstado, double totalOriginal)
        {
            // Regla 1: Validar si el cliente está activo
            if (clienteEstado != "Activo")
            {
                throw new InvalidOperationException("No se pueden crear pedidos para clientes inactivos.");
            }

            double totalFinal = totalOriginal;

            // Regla 2: Descuento VIP automático del 10% si supera $500.00
            if (clienteNivel == "VIP" && totalOriginal > 500.00)
            {
                totalFinal = totalOriginal * 0.90; // Aplica 10% de descuento
                Console.WriteLine($"[OrderService] Cliente VIP detectado. Descuento aplicado. Total final: ${totalFinal}");
            }

            // Regla 3: Procesar Pago mediante pasarela externa
            Console.WriteLine("[OrderService] Iniciando procesamiento de pago...");
            bool pagoExitoso = await _paymentGateway.ProcessPaymentAsync(clienteId, totalFinal);

            string estadoPedido;
            if (pagoExitoso)
            {
                // Si supera $1,000 USD, requiere revisión adicional según la política de pagos
                if (totalFinal > 1000.00)
                {
                    estadoPedido = "Pendiente"; // Queda pendiente de revisión de fraude
                    Console.WriteLine("[OrderService] Pedido mayor a $1,000. Estado: Pendiente (Bajo revisión).");
                }
                else
                {
                    estadoPedido = "Pagado";
                    Console.WriteLine("[OrderService] Pago exitoso. Estado: Pagado.");
                }
            }
            else
            {
                // Si falla el pago, guardamos temporalmente como Pendiente para reintento automático
                estadoPedido = "Pendiente";
                Console.WriteLine("[OrderService] Pago fallido o timeout. Estado: Pendiente (Para reintento).");
            }

            return new OrderResult
            {
                Exitoso = true,
                TotalCobrado = totalFinal,
                EstadoFinal = estadoPedido
            };
        }
    }

    public class OrderResult
    {
        public bool Exitoso { get; set; }
        public double TotalCobrado { get; set; }
        public string EstadoFinal { get; set; } = string.Empty;
    }
}
