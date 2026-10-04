import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { ApiService } from '../../services/api.service';
import { AuthService } from '../../services/auth.service';
import { PuntoEmision, TarifaIva } from '../../models/models';

@Component({
  selector: 'app-configuracion',
  imports: [FormsModule, DatePipe],
  templateUrl: './configuracion.html',
})
export class Configuracion implements OnInit {
  private readonly api = inject(ApiService);
  readonly auth = inject(AuthService);

  readonly tarifas = signal<TarifaIva[]>([]);
  readonly puntos = signal<PuntoEmision[]>([]);
  readonly reemplazando = signal<number | null>(null);
  readonly mensaje = signal('');
  readonly error = signal('');

  nueva = { codigoSri: '', porcentaje: 0, descripcion: '', vigenteDesde: '' };

  ngOnInit() {
    this.cargar();
    this.api.getPuntosEmision().subscribe((p) => this.puntos.set(p));
  }

  cargar() {
    this.api.getTarifasIva().subscribe((t) => this.tarifas.set(t));
  }

  abrir(t: TarifaIva) {
    this.error.set('');
    this.mensaje.set('');
    this.nueva = { codigoSri: '', porcentaje: t.porcentaje, descripcion: '', vigenteDesde: '' };
    this.reemplazando.set(this.reemplazando() === t.id ? null : t.id);
  }

  reemplazar(id: number) {
    this.error.set('');
    this.api.reemplazarTarifa(id, { ...this.nueva, porcentaje: +this.nueva.porcentaje }).subscribe({
      next: (t) => {
        this.reemplazando.set(null);
        this.mensaje.set(`Listo: los productos pasan a "${t.descripcion}" desde ${t.vigenteDesde}. Las facturas anteriores conservan su IVA.`);
        this.cargar();
      },
      error: (e) => this.error.set(e.error?.mensaje ?? e.error?.title ?? 'No se pudo reemplazar la tarifa'),
    });
  }
}
