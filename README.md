# Sistema de Gestión — Chocolatería La Shiliquita

> Aplicación de escritorio para gestionar las ventas, el inventario, la producción y la caja de una chocolatería artesanal con varias sedes.

---

## Datos del proyecto

| | |
|---|---|
| **Institución** | Universidad Privada del Norte |
| **Facultad / Escuela** | Ingeniería |
| **Curso** | Base de Datos Avanzada y Big Data |
| **Docente** | Kenny Uriarte Cortegana |
| **Ciclo / Periodo** | 2026 - II |

**Autores**

- Giancarlos Fabián Castañeda Murga
- Merly Jhudit Llaxa Lozano
- Richar Cerdan Ramos
- Kevin Tasilla Llanos
- Dulce María de Fátima Portal Huaman
- Najhuvi Calderón Goicochea

---

## 1. Introducción

La Shiliquita es una chocolatería que, como muchos pequeños negocios en el Perú, venía llevando su operación diaria entre cuadernos, hojas de cálculo y la memoria de quienes atienden. Eso funciona mientras el negocio es pequeño, pero empieza a fallar cuando hay más de una sede, cuando la materia prima se compra por lotes o cuando al cerrar el día los números de la caja no cuadran.

Este proyecto nace de esa necesidad concreta: construir un sistema que ordene la información del negocio en un solo lugar y que sea lo bastante sencillo para usarse en el mostrador, sin conocimientos técnicos.

## 2. Problemática

Antes del sistema, la chocolatería enfrentaba principalmente estas dificultades:

- **Ventas sin registro centralizado**, lo que hacía difícil saber qué productos se vendían más o por qué medio pagaban los clientes.
- **Inventario por sede poco confiable**, sin un historial claro de ingresos, salidas y ajustes.
- **Compras de materia prima sin trazabilidad** de proveedores ni de lotes.
- **Producción sin control** sobre cuánta materia prima consume cada lote de producto terminado.
- **Cierres de caja manuales**, con varios métodos de pago (efectivo, Yape, Plin y tarjeta) difíciles de conciliar.

## 3. Objetivos

### Objetivo general
Desarrollar un sistema de gestión de escritorio que centralice y automatice los procesos operativos de la chocolatería La Shiliquita.

### Objetivos específicos
1. Registrar las ventas mediante un catálogo visual, con descuentos opcionales y emisión de ticket.
2. Controlar el inventario de cada sede con un historial completo de movimientos.
3. Gestionar materia prima, proveedores, compras por lote y órdenes de producción.
4. Llevar el control de caja diario por método de pago, incluyendo su cierre.
5. Ofrecer un dashboard y reportes exportables que apoyen la toma de decisiones.

## 4. Alcance y módulos

El sistema se desarrolló de forma incremental, por etapas. Cada etapa se dividió en dos partes: primero la capa de datos y negocio (A) y luego las pantallas (B), comprobando que compilara y funcionara antes de avanzar.

| Etapa | Módulo | Qué permite hacer |
|:---:|---|---|
| 1–2 | Base y estructura | Modelo de datos, conexión, menú principal y catálogos base |
| 3 | **Ventas** | Catálogo en tarjetas, venta al público general, descuento opcional y ticket |
| 4 | **Inventario por sede** | Pestañas de *Existencias* y *Movimientos*; ingresos, salidas y ajustes |
| 5.1 | **Materia prima** | Registro en kg o unidades, con control por lote (`LOT-AAAAMM-NN`) |
| 5.2 | **Proveedores y compras** | Gestión de proveedores e historial de compras |
| 5.3 | **Producción** | Recetas y órdenes de producción que descuentan materia prima |
| 6 | **Caja y cierre** | Movimientos de caja por método de pago y cierre diario |
| 7 | **Dashboard y reportes** | Indicadores, gráficos y reportes exportables a PDF y CSV |

Los movimientos económicos se clasifican en seis tipos:

| Tipo | Naturaleza |
|---|---|
| Venta | Ingreso |
| Pedido | Ingreso |
| Compra de materia prima | Egreso |
| Gasto operativo | Egreso |
| Transporte | Egreso |
| Servicios | Egreso |

## 5. Arquitectura

El sistema sigue una **arquitectura en capas**, que separa responsabilidades y facilita el mantenimiento:

```
┌─────────────────────────────────────┐
│  Presentación (WinForms)            │  UcVentas, UcInventario, UcCaja, FrmMateriaPrima…
├─────────────────────────────────────┤
│  Negocio                            │  VentaNegocio, InventarioNegocio, CajaNegocio…
├─────────────────────────────────────┤
│  Datos                              │  VentaDatos, InventarioDatos, CompraDatos…
├─────────────────────────────────────┤
│  Entidades                          │  Clases del dominio compartidas por todas las capas
└─────────────────────────────────────┘
                  │
                  ▼
          SQL Server (base relacional)
```

- **Entidades:** representan los objetos del negocio (producto, venta, lote, proveedor, etc.).
- **Datos:** se encarga del acceso a SQL Server.
- **Negocio:** aplica las reglas (validaciones, cálculo de totales, descuento de stock).
- **Presentación:** pantallas construidas con *User Controls* que se cargan dentro de un formulario principal.

## 6. Tecnologías utilizadas

| Herramienta | Uso |
|---|---|
| C# / .NET Framework | Lenguaje y plataforma de desarrollo |
| Windows Forms | Interfaz de usuario de escritorio |
| SQL Server | Motor de base de datos |
| Visual Studio | Entorno de desarrollo |
| PDFsharp 1.50.5147 | Generación de reportes en PDF |
| Git y GitHub | Control de versiones |

## 7. Requisitos e instalación

### Requisitos
- Windows 10 u 11
- Visual Studio 2019 o superior (con la carga de trabajo *Desarrollo de escritorio .NET*)
- SQL Server 2019 o superior y SQL Server Management Studio

### Pasos
1. Clonar el repositorio:
   ```bash
   git clone https://github.com/Fab-CastMrg/BaseDatos_Avanz_BigData_Proyecto.git
   ```
2. Ejecutar el script de base de datos en SQL Server Management Studio.
3. Abrir la solución `.sln` en Visual Studio.
4. Ajustar la cadena de conexión en `App.config` según el servidor.
5. Restaurar los paquetes NuGet (PDFsharp) y ejecutar con **F5**.

> **Nota:** la base incluye datos de ejemplo pensados para la presentación académica. No corresponden al inventario real de la empresa.

## 8. Resultados

Al cierre del proyecto, el sistema cubre el ciclo completo de la operación: desde la compra de la materia prima, pasando por la producción y el inventario de cada sede, hasta la venta y el cierre de caja. El dashboard muestra, entre otros indicadores, las ventas por categoría de producto y por método de pago, y los reportes pueden exportarse a PDF o CSV para compartirlos o archivarlos.

## 9. Lecciones aprendidas

Más allá del código, este proyecto nos dejó algunas ideas que queremos rescatar:

- **Avanzar por etapas pequeñas funciona.** Separar cada módulo en "datos y negocio" y luego "pantallas" permitió detectar errores temprano, sin que se acumularan.
- **La arquitectura en capas se agradece después.** Cuando hubo que agregar un módulo nuevo, no fue necesario tocar lo que ya funcionaba.
- **Los datos de ejemplo no son la realidad.** Al acercar el sistema a la empresa quedó claro que el inventario real es distinto y que hay detalles del negocio que solo aparecen al usarlo día a día.

## 10. Trabajo futuro

- Conexión a una base de datos remota, para que varias sedes trabajen sobre la misma información.
- Instalador para distribuir el sistema sin necesidad de Visual Studio en cada equipo.
- Migración de la base de ejemplo a los datos reales de la empresa.
- Integración con el *data warehouse* y los tableros de Power BI desarrollados en el componente de inteligencia de negocios del proyecto.
- Alertas automáticas de stock mínimo.

---

Proyecto desarrollado con fines académicos para la chocolatería La Shiliquita — Universidad Privada del Norte, 2026 - II.
