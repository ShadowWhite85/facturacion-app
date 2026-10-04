import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ApiService } from '../../services/api.service';
import { CuentaPorCobrar, EstadoCuenta, FORMAS_PAGO, FormaPago, nombreFormaPago } from '../../models/models';

@Component({
  selector: 'app-cobranzas',
  imports: [FormsModule, CurrencyPipe, DatePipe],
  templateUrl: './cobranzas.html',
})
export class Cobranzas implements OnInit {
  private readonly api = inject(ApiService);

  /** Un abono no se paga a crédito. */
  readonly formasPago = FORMAS_PAGO.filter((f) => f.valor !== 'Credito');
  readonly nombreFormaPago = nombreFormaPago;
  readonly estado = signal<EstadoCuenta>('Pendiente');
  readonly cuentas = signal<CuentaPorCobrar[]>([]);
  readonly cargando = signal(true);
  readonly error = signal('');
  readonly abriendo = signal<number | null>(null);

  readonly totalPorCobrar = computed(() => this.cuentas().reduce((acc, c) => acc + c.saldo, 0));
  readonly totalVencido = computed(() =>
    this.cuentas().filter((c) => c.diasVencida > 0).reduce((acc, c) => acc + c.saldo, 0)
  );

  abono: { valor: number; formaPago: FormaPago } = { valor: 0, formaPago: 'Efectivo' };

  ngOnInit() {
    this.cargar();
  }

  cargar() {
    this.cargando.set(true);
    this.api.getCuentasPorCobrar(this.estado()).subscribe({
      next: (data) => {
        this.cuentas.set(data);
        this.cargando.set(false);
      },
      error: () => this.cargando.set(false),
    });
  }

  abrirAbono(cuenta: CuentaPorCobrar) {
    this.error.set('');
    this.abono = { valor: cuenta.saldo, formaPago: 'Efectivo' };
    this.abriendo.set(this.abriendo() === cuenta.id ? null : cuenta.id);
  }

  registrar(cuentaId: number) {
    this.error.set('');
    this.api.registrarAbono(cuentaId, +this.abono.valor, this.abono.formaPago).subscribe({
      next: () => {
        this.abriendo.set(null);
        this.cargar();
      },
      error: (e) => this.error.set(e.error?.mensaje ?? 'No se pudo registrar el abono'),
    });
  }
}
