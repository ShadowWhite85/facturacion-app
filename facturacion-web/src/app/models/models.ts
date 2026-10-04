export type TipoProducto = 'Bien' | 'Servicio' | 'Combo';
export type FormaPago =
  | 'Efectivo'
  | 'Transferencia'
  | 'TarjetaDebito'
  | 'TarjetaCredito'
  | 'DineroElectronico'
  | 'Credito';
export type TipoMovimiento = 'Ingreso' | 'Venta' | 'AnulacionVenta' | 'Ajuste' | 'SaldoInicial';
export type EstadoFactura = 'Emitida' | 'Anulada';
export type EstadoCuenta = 'Pendiente' | 'Pagada' | 'Anulada';

export const FORMAS_PAGO: { valor: FormaPago; nombre: string }[] = [
  { valor: 'Efectivo', nombre: 'Efectivo' },
  { valor: 'Transferencia', nombre: 'Transferencia' },
  { valor: 'DineroElectronico', nombre: 'Deuna / billetera' },
  { valor: 'TarjetaDebito', nombre: 'Tarjeta de débito' },
  { valor: 'TarjetaCredito', nombre: 'Tarjeta de crédito' },
  { valor: 'Credito', nombre: 'Crédito (cuenta por cobrar)' },
];

export const nombreFormaPago = (f: FormaPago) => FORMAS_PAGO.find((x) => x.valor === f)?.nombre ?? f;

export interface ComponenteCombo {
  productoId: number;
  productoNombre: string;
  cantidad: number;
}

export interface Producto {
  id: number;
  codigo: string;
  nombre: string;
  descripcion?: string;
  precio: number;
  tipo: TipoProducto;
  tarifaIvaId: number;
  tarifaIva: string;
  porcentajeIva: number;
  stock: number | null;
  stockMinimo: number;
  bajoMinimo: boolean;
  activo: boolean;
  componentes: ComponenteCombo[];
}

export interface CrearProducto {
  codigo: string;
  nombre: string;
  descripcion?: string;
  precio: number;
  tipo: TipoProducto;
  tarifaIvaId: number;
  stockInicial: number;
  stockMinimo: number;
  componentes: { productoId: number; cantidad: number }[];
}

export interface Cliente {
  id: number;
  tipoIdentificacion: string;
  identificacion: string;
  nombre: string;
  email?: string;
  telefono?: string;
  direccion?: string;
}

export interface DetalleFactura {
  productoId: number;
  productoNombre: string;
  cantidad: number;
  precioUnitario: number;
  porcentajeIva: number;
  subtotal: number;
  valorIva: number;
}

export interface Pago {
  formaPago: FormaPago;
  valor: number;
  plazoDias?: number | null;
}

export interface Factura {
  id: number;
  numero: string;
  puntoEmision: string;
  fechaEmision: string;
  clienteNombre: string;
  clienteIdentificacion: string;
  detalles: DetalleFactura[];
  pagos: Pago[];
  subtotal: number;
  totalIva: number;
  total: number;
  estado: EstadoFactura;
  saldoPendiente: number | null;
  creadoPor: string;
}

export interface CrearFactura {
  clienteId: number;
  puntoEmisionId: number;
  detalles: { productoId: number; cantidad: number }[];
  pagos: Pago[];
}

export interface TarifaIva {
  id: number;
  codigoSri: string;
  porcentaje: number;
  descripcion: string;
  vigenteDesde: string;
  vigenteHasta: string | null;
  vigente: boolean;
}

export interface PuntoEmision {
  id: number;
  serie: string;
  nombre: string;
  bodegaId: number;
  bodega: string;
  secuencialActual: number;
}

export interface Bodega {
  id: number;
  nombre: string;
}

export interface StockBodega {
  productoId: number;
  codigo: string;
  producto: string;
  bodegaId: number;
  bodega: string;
  cantidad: number;
  stockMinimo: number;
  bajoMinimo: boolean;
}

export interface Movimiento {
  id: number;
  fecha: string;
  bodega: string;
  tipo: TipoMovimiento;
  cantidad: number;
  saldoResultante: number;
  factura: string | null;
  detalle: string | null;
  usuario: string;
}

export interface Abono {
  id: number;
  fecha: string;
  valor: number;
  formaPago: FormaPago;
  usuario: string;
}

export interface CuentaPorCobrar {
  id: number;
  facturaId: number;
  factura: string;
  cliente: string;
  clienteIdentificacion: string;
  valor: number;
  saldo: number;
  fechaVencimiento: string;
  diasVencida: number;
  estado: EstadoCuenta;
  abonos: Abono[];
}
