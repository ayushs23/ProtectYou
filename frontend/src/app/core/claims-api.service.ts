import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ClaimDetails,
  ClaimInput,
  ClaimStatus,
  DashboardSummary,
  PagedClaims,
} from './claim.models';

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api';

  getDashboard(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.baseUrl}/dashboard/summary`);
  }

  getClaims(search = '', status = '', newestFirst = true): Observable<PagedClaims> {
    let params = new HttpParams().set('newestFirst', newestFirst).set('page', 1).set('pageSize', 100);
    if (search.trim()) params = params.set('search', search.trim());
    if (status) params = params.set('status', status);
    return this.http.get<PagedClaims>(`${this.baseUrl}/claims`, { params });
  }

  getClaim(id: string): Observable<ClaimDetails> {
    return this.http.get<ClaimDetails>(`${this.baseUrl}/claims/${id}`);
  }

  createClaim(input: ClaimInput): Observable<ClaimDetails> {
    return this.http.post<ClaimDetails>(`${this.baseUrl}/claims`, input);
  }

  updateClaim(id: string, input: ClaimInput): Observable<ClaimDetails> {
    return this.http.put<ClaimDetails>(`${this.baseUrl}/claims/${id}`, input);
  }

  updateStatus(id: string, status: ClaimStatus): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/claims/${id}/status`, { status });
  }

  assignRepairer(id: string, repairerName: string | null): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/claims/${id}/repairer`, { repairerName });
  }

  addProcess(id: string, name: string, notes: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/claims/${id}/processes`, { name, notes });
  }

  sendMessage(id: string, body: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/claims/${id}/messages`, { body });
  }

  uploadAttachment(id: string, file: File): Observable<unknown> {
    const data = new FormData();
    data.append('file', file, file.name);
    return this.http.post(`${this.baseUrl}/claims/${id}/attachments`, data);
  }

  downloadAttachment(claimId: string, attachmentId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/claims/${claimId}/attachments/${attachmentId}`, {
      responseType: 'blob',
    });
  }

  archiveClaim(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/claims/${id}`);
  }
}
