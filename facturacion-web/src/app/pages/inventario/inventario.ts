import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { AuthService } from '../../services/auth.service';
import { Bodega, Movimiento, Producto, StockBodega, TipoMovimiento } from '../../models/models';

const NOMBRES_MOVIMIENTO: Record<TipoMovimiento, string> = {
  SaldoInicial: 'Saldo inicial',
  Ingreso: 'Ingreso (compra)',
  Venta: 'Venta',
  AnulacionVenta: 'Anulación de venta',
  Ajuste: 'Ajuste',
};

@Component({
  selector: 'app-inventario',
  imports: [FormsModule, DatePipe],
  templateUrl: './inventario.html',
})
export class Inventario implements OnInit {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  readonly auth = inject(AuthService);

  readonly stock = signal<StockBodega[]>([]);
  readonly soloBajoMinimo = signal(false);
  readonly bienes = signal<Producto[]>([]);
  readonly bodegas = signal<Bodega[]>([]);
  readonly productoId = signal<number>(0);
  readonly kardex = signal<Movimiento[]>([]);
  readonly error = signal('');

  readonly producto = computed(() => this.bienes().find((p) => p.id === this.productoId()));

  movimiento: { bodegaId: number; tipo: 'Ingreso' | 'Ajuste'; cantidad: number; detalle: string } = {
    bodegaId: 1,
    tipo: 'Ingreso',
    cantidad: 1,
    detalle: '',
  };

  nombreMovimiento = (t: TipoMovimiento) => NOMBRES_MOVIMIENTO[t];

  ngOnInit() {
    this.cargarStock();
    this.api.getBodegas().subscribe((b) => this.bodegas.set(b));
    this.api.getProductos().subscribe((p) => {
      this.bienes.set(p.filter((x) => x.tipo === 'Bien'));
      const desdeRuta = Number(this.route.snapshot.queryParamMap.get('producto'));
      if (desdeRuta) this.verKardex(desdeRuta);
    });
  }

  cargarStock() {
    this.api.getStock(this.soloBajoMinimo()).subscribe((s) => this.stock.set(s));
  }

  verKardex(productoId: number) {
    this.productoId.set(productoId);
    this.api.getKardex(productoId).subscribe((k) => this.kardex.set(k));
  }

  registrar() {
    this.error.set('');
    this.api
      .registrarMovimiento({ productoId: this.productoId(), ...this.movimiento, cantidad: +this.movimiento.cantidad })
      .subscribe({
        next: () => {
          this.movimiento = { ...this.movimiento, cantidad: 1, detalle: '' };
          this.verKardex(this.productoId());
          this.cargarStock();
        },
        error: (e) =>
          this.error.set(
            e.status === 403 ? 'Solo el administrador puede registrar ajustes.' : (e.error?.mensaje ?? 'No se pudo registrar')
          ),
      });
  }
}
