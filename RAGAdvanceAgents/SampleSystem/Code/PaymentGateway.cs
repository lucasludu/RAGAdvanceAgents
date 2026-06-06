using System;
using System.Threading.Tasks;

namespace RAGAdvanceAgents.SampleSystem.Code
{
    public class PaymentGateway
    {
        /// <summary>
        /// Simula el procesamiento de un pago con una pasarela de pago de terceros.
        /// </summary>
        public async Task<bool> ProcessPaymentAsync(int clienteId, double monto)
        {
            // Simular delay de comunicación de red
            await Task.Delay(300);

            // Simulación simple:
            // Si el monto termina en .99 simulamos un fallo de fondos insuficientes
            if (monto % 1 == 0.99)
            {
                Console.WriteLine($"[PaymentGateway] Transacción rechazada para cliente {clienteId}: Fondos insuficientes.");
                return false;
            }

            Console.WriteLine($"[PaymentGateway] Transacción exitosa para cliente {clienteId} por un monto de ${monto}.");
            return true;
        }
    }
}
