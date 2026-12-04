import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

import { Product, ProductResponse } from '../models/product';

@Injectable({
  providedIn: 'root'
})
export class ProductService {

  private http = inject(HttpClient);

  private readonly apiUrl =
    'https://dummyjson.com/products';

  // Get all products
  getProducts(): Observable<ProductResponse> {

    const params = new HttpParams()
      .set('limit', 100);

    return this.http.get<ProductResponse>(
      this.apiUrl,
      { params }
    );
  }

  // Search products
  searchProducts(
    searchTerm: string
  ): Observable<ProductResponse> {

    const params = new HttpParams()
      .set('q', searchTerm)
      .set('limit', 100);

    return this.http.get<ProductResponse>(
      `${this.apiUrl}/search`,
      { params }
    );
  }

  // Get product by ID
  getProductById(id: number): Observable<Product> {

    return this.http.get<Product>(
      `${this.apiUrl}/${id}`
    );
  }
}