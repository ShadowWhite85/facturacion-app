import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe } from '@angular/common';
import { Router } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { Cliente, FORMAS_PAGO, Pago, Producto, PuntoEmision } from '../../models/models';

interface LineaFactura {
  productoId: number;
  cantidad: number;
}

/** Mismo redondeo que la API: 2 decimales, mitades hacia arriba. */
const redondear = (v: number) => Math.round((v + Number.EPSILON) * 100) / 100;

@Component({
  selector: 'app-nueva-factura',
  imports: [FormsModule, CurrencyPipe],
  templateUrl: './nueva-factura.html',
})
export class NuevaFactura implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  readonly formasPago = FORMAS_PAGO;
  readonly clientes = signal<Cliente[]>([]);
  readonly productos = signal<Producto[]>([]);
  readonly puntos = signal<PuntoEmision[]>([]);
  readonly puntoEmisionId = signal<number>(1);
  readonly clienteId = signal<number>(0);
  readonly lineas = signal<LineaFactura[]>([{ productoId: 0, cantidad: 1 }]);
  /** Vacío = todo en efectivo. */
  readonly pagos = signal<Pago[]>([]);
  readonly error = signal('');

  readonly totales = computed(() => {
    let subtotal = 0;
    let iva = 0;
    for (const l of this.lineas()) {
      const p = this.productos().find((x) => x.id === l.productoId);
      if (!p) continue;
      const sub = redondear(p.precio * l.cantidad);
      subtotal += sub;
      iva += redondear((sub * p.porcentajeIva) / 100);
    }
    return { subtotal: redondear(subtotal), iva: redondear(iva), total: redondear(subtotal + iva) };
  });

  readonly sumaPagos = computed(() => redondear(this.pagos().reduce((acc, p) => acc + (+p.valor || 0), 0)));
  readonly restante = computed(() => redondear(this.totales().total - this.sumaPagos()));
  readonly pagosCuadran = computed(() => this.pagos().length === 0 || this.restante() === 0);

  ngOnInit() {
    this.api.getClientes().subscribe((c) => this.clientes.set(c));
    this.api.getProductos().subscribe((p) => this.productos.set(p));
    this.api.getPuntosEmision().subscribe((p) => this.puntos.set(p));
  }

  agregarLinea() {
    this.lineas.update((l) => [...l, { productoId: 0, cantidad: 1 }]);
  }

  actualizarLinea(index: number, cambios: Partial<LineaFactura>) {
    this.lineas.update((l) => l.map((linea, i) => (i === index ? { ...linea, ...cambios } : linea)));
  }

  agregarPago() {
    const valor = this.pagos().length === 0 ? this.totales().total : Math.max(this.restante(), 0);
    this.pagos.update((p) => [...p, { formaPago: p.length === 0 ? 'Efectivo' : 'Credito', valor, plazoDias: 15 }]);
  }

  actualizarPago(index: number, cambios: Partial<Pago>) {
    this.pagos.update((p) => p.map((pago, i) => (i === index ? { ...pago, ...cambios } : pago)));
  }

  quitarPago(index: number) {
    this.pagos.update((p) => p.filter((_, i) => i !== index));
  }

  emitir() {
    this.error.set('');
    this.api
      .crearFactura({
        clienteId: this.clienteId(),
        puntoEmisionId: this.puntoEmisionId(),
        detalles: this.lineas().filter((l) => l.productoId > 0 && l.cantidad > 0),
        pagos: this.pagos().map((p) => ({
          formaPago: p.formaPago,
          valor: +p.valor,
          plazoDias: p.formaPago === 'Credito' ? p.plazoDias : null,
        })),
      })
      .subscribe({
        next: () => this.router.navigate(['/facturas']),
        error: (e) => this.error.set(e.error?.mensaje ?? 'Error al emitir la factura'),
      });
  }
}
