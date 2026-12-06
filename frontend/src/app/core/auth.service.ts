import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';

interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  name: string;
  role: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly tokenKey = 'protectyou.accessToken';
  private readonly nameKey = 'protectyou.profileName';
  private readonly roleKey = 'protectyou.profileRole';

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      tap((response) => {
        sessionStorage.setItem(this.tokenKey, response.accessToken);
        sessionStorage.setItem(this.nameKey, response.name);
        sessionStorage.setItem(this.roleKey, response.role);
      }),
    );
  }

  get accessToken(): string | null {
    const token = sessionStorage.getItem(this.tokenKey);
    if (!token || !this.isTokenValid(token)) {
      this.clear();
      return null;
    }
    return token;
  }

  get profile(): { name: string; role: string } {
    return {
      name: sessionStorage.getItem(this.nameKey) ?? 'Claims Adjuster',
      role: sessionStorage.getItem(this.roleKey) ?? 'Adjuster',
    };
  }

  logout(): void {
    this.clear();
    void this.router.navigate(['/login']);
  }

  private clear(): void {
    sessionStorage.removeItem(this.tokenKey);
    sessionStorage.removeItem(this.nameKey);
    sessionStorage.removeItem(this.roleKey);
  }

  private isTokenValid(token: string): boolean {
    try {
      const payloadPart = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const base64 = payloadPart.padEnd(Math.ceil(payloadPart.length / 4) * 4, '=');
      const payload = JSON.parse(atob(base64)) as { exp?: number };
      return typeof payload.exp === 'number' && payload.exp * 1000 > Date.now();
    } catch {
      return false;
    }
  }
}
