import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, Observable } from 'rxjs';

import { ProductResponse } from '../models/product';

@Injectable({
  providedIn: 'root'
})
export class DashboardService {

  private http = inject(HttpClient);

  private readonly baseUrl = 'https://dummyjson.com';

  getDashboardData(): Observable<any> {

    return forkJoin({

      products: this.http.get<ProductResponse>(
        `${this.baseUrl}/products?limit=100`
      ),

      orders: this.http.get<any>(
        `${this.baseUrl}/carts`
      ),

      customers: this.http.get<any>(
        `${this.baseUrl}/users?limit=100`
      ),

      categories: this.http.get<any[]>(
        `${this.baseUrl}/products/categories`
      )

    });
  }
}