import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { AuthService } from '../../services/auth.service';
import { CrearProducto, Producto, TarifaIva } from '../../models/models';

const productoVacio = (): CrearProducto => ({
  codigo: '',
  nombre: '',
  precio: 0,
  tipo: 'Bien',
  tarifaIvaId: 3,
  stockInicial: 0,
  stockMinimo: 0,
  componentes: [],
});

@Component({
  selector: 'app-productos',
  imports: [FormsModule, DecimalPipe, RouterLink],
  templateUrl: './productos.html',
})
export class Productos implements OnInit {
  private readonly api = inject(ApiService);
  readonly auth = inject(AuthService);

  readonly productos = signal<Producto[]>([]);
  readonly tarifas = signal<TarifaIva[]>([]);
  readonly busqueda = signal('');
  readonly cargando = signal(false);
  readonly error = signal('');

  /** Solo los bienes pueden ser componentes de un combo. */
  readonly bienes = computed(() => this.productos().filter((p) => p.tipo === 'Bien'));

  nuevo = productoVacio();

  ngOnInit() {
    this.cargar();
    this.api.getTarifasIva(true).subscribe((t) => this.tarifas.set(t));
  }

  cargar() {
    this.cargando.set(true);
    this.api.getProductos(this.busqueda() || undefined).subscribe({
      next: (data) => {
        this.productos.set(data);
        this.cargando.set(false);
      },
      error: () => {
        this.error.set('No se pudo conectar con la API. ¿Está corriendo en http://localhost:5059?');
        this.cargando.set(false);
      },
    });
  }

  agregarComponente() {
    this.nuevo.componentes = [...this.nuevo.componentes, { productoId: 0, cantidad: 1 }];
  }

  quitarComponente(index: number) {
    this.nuevo.componentes = this.nuevo.componentes.filter((_, i) => i !== index);
  }

  crear() {
    this.error.set('');
    const producto: CrearProducto = {
      ...this.nuevo,
      stockInicial: this.nuevo.tipo === 'Bien' ? this.nuevo.stockInicial : 0,
      stockMinimo: this.nuevo.tipo === 'Bien' ? this.nuevo.stockMinimo : 0,
      componentes: this.nuevo.tipo === 'Combo' ? this.nuevo.componentes.filter((c) => c.productoId > 0) : [],
    };
    this.api.crearProducto(producto).subscribe({
      next: () => {
        this.nuevo = productoVacio();
        this.cargar();
      },
      error: (e) => this.error.set(e.error?.mensaje ?? 'Error al crear el producto'),
    });
  }
}
