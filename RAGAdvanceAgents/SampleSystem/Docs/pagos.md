# Manual de Procesamiento de Pagos

El procesamiento de pagos en nuestra plataforma es gestionado a través de integraciones con pasarelas de pago externas (Stripe y PayPal) y está automatizado mediante la clase `PaymentGateway`.

## Métodos de Pago Permitidos
*   **Tarjetas de Crédito/Débito:** Procesadas principalmente vía Stripe.
*   **Transferencia Bancaria:** Solo permitida para clientes con nivel **VIP**. Requiere aprobación manual de tesorería y el pedido se crea en estado `Pendiente`.

## Políticas y Reglas de Negocio para Pagos
1.  **Validación de Transacciones Grandes:** Cualquier transacción de pago que supere los **$1,000.00 USD** se considera "Transacción de Alto Valor". Estas transacciones:
    *   Requieren una verificación de antifraude adicional de 3D Secure activa.
    *   Si el pago es exitoso pero no pasa los controles automáticos de riesgo de la pasarela, se guarda en la base de datos con el estado de pedido `Pendiente` (en lugar de `Pagado`) y se dispara un evento de integración `OrderPendingPaymentReviewEvent`.
2.  **Tratamiento de Fallos en el Pago:**
    *   Si la pasarela retorna un rechazo por fondos insuficientes, el flujo de compra se detiene de inmediato, no se guarda el registro de pedido en la base de datos de producción y se lanza una excepción de dominio `PaymentRejectedException`.
    *   Si ocurre un timeout (pérdida de conexión de red con el proveedor de pagos), el pedido se crea en la base de datos con el estado `Pendiente` para no perder la intención de compra del cliente, y se reintenta el cobro en un proceso en segundo plano (Background Worker).
