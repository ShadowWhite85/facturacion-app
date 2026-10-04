import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../environments/environment';
import {
  Abono,
  Bodega,
  Cliente,
  CrearFactura,
  CrearProducto,
  CuentaPorCobrar,
  EstadoCuenta,
  Factura,
  FormaPago,
  Movimiento,
  Producto,
  PuntoEmision,
  StockBodega,
  TarifaIva,
} from '../models/models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // ===== Productos =====
  getProductos(busqueda?: string) {
    return this.http.get<Producto[]>(`${this.base}/productos`, {
      params: busqueda ? { busqueda } : {},
    });
  }

  crearProducto(producto: CrearProducto) {
    return this.http.post<Producto>(`${this.base}/productos`, producto);
  }

  // ===== Clientes =====
  getClientes() {
    return this.http.get<Cliente[]>(`${this.base}/clientes`);
  }

  // ===== Facturas =====
  getFacturas() {
    return this.http.get<Factura[]>(`${this.base}/facturas`);
  }

  crearFactura(factura: CrearFactura) {
    return this.http.post<Factura>(`${this.base}/facturas`, factura);
  }

  anularFactura(id: number) {
    return this.http.post(`${this.base}/facturas/${id}/anular`, {});
  }

  descargarPdf(id: number) {
    return this.http.get(`${this.base}/facturas/${id}/pdf`, { responseType: 'blob' });
  }

  descargarXml(id: number) {
    return this.http.get(`${this.base}/facturas/${id}/xml`, { responseType: 'blob' });
  }

  // ===== Catálogos =====
  getTarifasIva(soloVigentes = false) {
    return this.http.get<TarifaIva[]>(`${this.base}/catalogos/tarifas-iva`, {
      params: soloVigentes ? { soloVigentes: true } : {},
    });
  }

  reemplazarTarifa(id: number, nueva: { codigoSri: string; porcentaje: number; descripcion: string; vigenteDesde: string }) {
    return this.http.post<TarifaIva>(`${this.base}/catalogos/tarifas-iva/${id}/reemplazar`, nueva);
  }

  getPuntosEmision() {
    return this.http.get<PuntoEmision[]>(`${this.base}/catalogos/puntos-emision`);
  }

  getBodegas() {
    return this.http.get<Bodega[]>(`${this.base}/catalogos/bodegas`);
  }

  // ===== Inventario =====
  getStock(soloBajoMinimo = false) {
    return this.http.get<StockBodega[]>(`${this.base}/inventario/stock`, {
      params: soloBajoMinimo ? { soloBajoMinimo: true } : {},
    });
  }

  getKardex(productoId: number, bodegaId?: number) {
    return this.http.get<Movimiento[]>(`${this.base}/inventario/kardex/${productoId}`, {
      params: bodegaId ? { bodegaId } : {},
    });
  }

  registrarMovimiento(mov: { productoId: number; bodegaId: number; tipo: 'Ingreso' | 'Ajuste'; cantidad: number; detalle?: string }) {
    return this.http.post<Movimiento>(`${this.base}/inventario/movimientos`, mov);
  }

  actualizarMinimo(productoId: number, bodegaId: number, stockMinimo: number) {
    return this.http.put(`${this.base}/inventario/minimo/${productoId}`, { bodegaId, stockMinimo });
  }

  // ===== Cobranzas =====
  getCuentasPorCobrar(estado: EstadoCuenta = 'Pendiente') {
    return this.http.get<CuentaPorCobrar[]>(`${this.base}/cuentasporcobrar`, { params: { estado } });
  }

  registrarAbono(cuentaId: number, valor: number, formaPago: FormaPago) {
    return this.http.post<Abono>(`${this.base}/cuentasporcobrar/${cuentaId}/abonos`, { valor, formaPago });
  }
}
