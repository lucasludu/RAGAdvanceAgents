# Arquitectura del Sistema de Pedidos y Compras

Este sistema está construido siguiendo los principios de **Arquitectura Cebolla (Onion Architecture)** y **Domain-Driven Design (DDD)** para garantizar desacoplamiento y testabilidad.

## Capas del Proyecto
1. **Core / Domain**: Contiene las entidades de negocio (`Order`, `Customer`, `Product`), excepciones de dominio y las interfaces de los repositorios. No tiene dependencias externas.
2. **Services / Application**: Define los casos de uso del sistema. Aquí se encuentra el servicio `OrderService`, el cual coordina la creación de pedidos, validaciones de reglas de negocio y el envío de notificaciones.
3. **Infrastructure**: Implementa las interfaces de repositorios para persistir los datos en SQL Server y la comunicación con servicios externos (ej. pasarelas de pago a través de `PaymentGateway`).

## Flujo de Creación de un Pedido (Order Creation Workflow)
Cuando un cliente inicia una compra, se ejecuta el siguiente flujo en la aplicación:
1. El controlador recibe el comando `CreateOrderCommand`.
2. Se invoca a `OrderService.CreateOrderAsync()`.
3. **Validación de Cliente:** Se verifica en la base de datos si el cliente existe, si su estado es `Activo` y si tiene un nivel de crédito adecuado.
4. **Validación de Stock y Precios:** Se comprueba la disponibilidad de los productos solicitados.
5. **Cálculo de Descuentos (Regla VIP):** Si el cliente tiene el nivel **VIP** en la tabla `Clientes`, se aplica un descuento automático del **10%** sobre el total de la orden si esta supera los $500.00 USD.
6. **Procesamiento de Pago:** Se invoca a `PaymentGateway.ProcessPaymentAsync()`. Si el pago es exitoso, el pedido se registra en la base de datos con el estado `Pagado`. Si el pago falla o está en revisión, el estado del pedido queda como `Pendiente`.
7. **Registro Físico:** Se insertan registros en las tablas `Pedidos` y `DetallesPedido` en la base de datos relacional.
