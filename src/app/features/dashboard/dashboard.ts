import {
  Component,
  OnInit,
  signal,
  computed,
  inject
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import {
  Subject,
  debounceTime,
  distinctUntilChanged,
  switchMap,
  catchError,
  of,
  startWith
} from 'rxjs';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { Product, ProductResponse } from '../../models/product';
import { ProductService } from '../../services/product';
import { DashboardService } from '../../services/dashboard';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss'
})
export class DashboardComponent implements OnInit {

  private productService = inject(ProductService);
  private dashboardService = inject(DashboardService);

  // RxJS search stream
  private searchSubject = new Subject<string>();

  // Local UI state using Signals
  products = signal<Product[]>([]);

  searchTerm = signal('');

  selectedCategory = signal('all');

  sortBy = signal('name');

  currentPage = signal(1);

  pageSize = signal(10);

  loading = signal(false);

  errorMessage = signal('');

  // Dashboard widget states
  totalRevenue = signal(0);

  totalOrders = signal(0);

  totalCustomers = signal(0);

  totalProducts = signal(0);

  categories = signal<string[]>([]);

  // Computed: Filter products
  filteredProducts = computed(() => {

    let result = [...this.products()];

    const category = this.selectedCategory();

    if (category !== 'all') {
      result = result.filter(
        product => product.category === category
      );
    }

    // Sorting
    switch (this.sortBy()) {

      case 'name':
        result.sort((a, b) =>
          a.title.localeCompare(b.title)
        );
        break;

      case 'priceLow':
        result.sort((a, b) => a.price - b.price);
        break;

      case 'priceHigh':
        result.sort((a, b) => b.price - a.price);
        break;

      case 'rating':
        result.sort((a, b) => b.rating - a.rating);
        break;
    }

    return result;
  });

  // Computed: Total pages
  totalPages = computed(() =>
    Math.max(
      1,
      Math.ceil(
        this.filteredProducts().length / this.pageSize()
      )
    )
  );

  // Computed: Paginated products
  paginatedProducts = computed(() => {

    const start =
      (this.currentPage() - 1) * this.pageSize();

    return this.filteredProducts().slice(
      start,
      start + this.pageSize()
    );
  });

  constructor() {

    // Search pipeline
    this.searchSubject.pipe(

      debounceTime(400),

      distinctUntilChanged(),

      switchMap(searchTerm => {

        this.loading.set(true);
        this.errorMessage.set('');

        const request$ = searchTerm.trim()
          ? this.productService.searchProducts(searchTerm.trim())
          : this.productService.getProducts();

        return request$.pipe(

          catchError(error => {

            console.error('Search API error:', error);

            this.errorMessage.set(
              'Unable to load products. Please try again.'
            );

            return of({
              products: [],
              total: 0,
              skip: 0,
              limit: 100
            } as ProductResponse);

          })

        );

      }),

      takeUntilDestroyed()

    ).subscribe(response => {

      this.products.set(response.products);

      this.currentPage.set(1);

      this.loading.set(false);

    });

  }

  ngOnInit(): void {

    this.loadDashboardData();

    // Initial product search
    this.searchSubject.next('');

  }

  // Load independent dashboard widgets
  loadDashboardData(): void {

    this.dashboardService.getDashboardData().subscribe({

      next: (response) => {

        const orders = response.orders.carts;

        this.totalRevenue.set(
          orders.reduce(
            (total: number, order: any) =>
              total + order.total,
            0
          )
        );

        this.totalOrders.set(orders.length);

        this.totalCustomers.set(
          response.customers.total
        );

        this.totalProducts.set(
          response.products.total
        );

        this.categories.set(
          response.categories.map(
            (category: any) => category.slug
          )
        );

      },

      error: (error) => {

        console.error(
          'Dashboard API error:',
          error
        );

        this.errorMessage.set(
          'Unable to load dashboard data.'
        );

      }

    });

  }

  // Search event
  onSearch(value: string): void {

    this.searchTerm.set(value);

    this.searchSubject.next(value);

  }

  // Category filter
  onCategoryChange(category: string): void {

    this.selectedCategory.set(category);

    this.currentPage.set(1);

  }

  // Sorting
  onSortChange(sort: string): void {

    this.sortBy.set(sort);

    this.currentPage.set(1);

  }

  // Pagination
  changePage(page: number): void {

    if (page >= 1 && page <= this.totalPages()) {
      this.currentPage.set(page);
    }

  }

}