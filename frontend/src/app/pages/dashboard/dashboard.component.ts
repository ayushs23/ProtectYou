import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BsDropdownModule } from 'ngx-bootstrap/dropdown';
import { forkJoin, Observable } from 'rxjs';
import { AuthService } from '../../core/auth.service';
import {
  ClaimDetails,
  ClaimInput,
  ClaimListItem,
  ClaimStatus,
  DashboardSummary,
} from '../../core/claim.models';
import { ClaimsApiService } from '../../core/claims-api.service';

const blankClaim = (): ClaimInput => ({
  claimantName: '',
  policyNumber: '',
  claimType: 'Motor',
  market: 'Singapore',
  description: '',
  estimatedLiability: 0,
  dueAtUtc: null,
});

@Component({
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FormsModule, RouterLink, BsDropdownModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly auth = inject(AuthService);

  readonly summary = signal<DashboardSummary | null>(null);
  readonly claims = signal<ClaimListItem[]>([]);
  readonly selected = signal<ClaimDetails | null>(null);
  readonly loading = signal(true);
  readonly loadingDetail = signal(false);
  readonly saving = signal(false);
  readonly pageError = signal('');
  readonly actionError = signal('');
  readonly notice = signal('');
  readonly editorOpen = signal(false);
  readonly profileOpen = signal(false);
  readonly editingId = signal<string | null>(null);
  readonly statuses: ClaimStatus[] = ['Open', 'InProgress', 'Completed'];
  readonly profile = this.auth.profile;
  readonly today = new Date();

  searchText = '';
  statusFilter = '';
  newestFirst = true;
  draft = blankClaim();
  repairerName = '';
  messageDraft = '';
  processName = '';
  processNotes = '';

  ngOnInit(): void {
    this.reload();
  }

  get donutStyle(): string {
    const data = this.summary();
    if (!data || !data.totalClaims) return 'conic-gradient(#e9eeee 0 100%)';
    const open = (data.openClaims / data.totalClaims) * 100;
    const progress = open + (data.inProgressClaims / data.totalClaims) * 100;
    return `conic-gradient(#e7a65b 0 ${open}%, #4b9b91 ${open}% ${progress}%, #547ca5 ${progress}% 100%)`;
  }

  get partnerMax(): number {
    return Math.max(1, ...(this.summary()?.partnerClaims.map((item) => item.openClaims) ?? [1]));
  }

  loadClaims(): void {
    this.api.getClaims(this.searchText, this.statusFilter, this.newestFirst).subscribe({
      next: (result) => this.claims.set(result.items),
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  reload(selectId?: string): void {
    this.loading.set(true);
    this.pageError.set('');
    forkJoin({
      dashboard: this.api.getDashboard(),
      claims: this.api.getClaims(this.searchText, this.statusFilter, this.newestFirst),
    }).subscribe({
      next: ({ dashboard, claims }) => {
        this.summary.set(dashboard);
        this.claims.set(claims.items);
        this.loading.set(false);
        if (selectId) this.openClaim(selectId);
      },
      error: (error: unknown) => {
        this.pageError.set(this.describeError(error));
        this.loading.set(false);
      },
    });
  }

  openClaim(id: string): void {
    this.loadingDetail.set(true);
    this.actionError.set('');
    this.api.getClaim(id).subscribe({
      next: (details) => {
        this.selected.set(details);
        this.repairerName = details.claim.assignedRepairer ?? '';
        this.loadingDetail.set(false);
      },
      error: (error: unknown) => {
        this.actionError.set(this.describeError(error));
        this.loadingDetail.set(false);
      },
    });
  }

  closeDetail(): void {
    this.selected.set(null);
    this.actionError.set('');
  }

  openCreate(): void {
    this.editingId.set(null);
    this.draft = blankClaim();
    this.actionError.set('');
    this.editorOpen.set(true);
  }

  openEdit(): void {
    const claim = this.selected()?.claim;
    if (!claim) return;
    this.editingId.set(claim.id);
    this.draft = {
      claimantName: claim.claimantName,
      policyNumber: claim.policyNumber,
      claimType: claim.claimType,
      market: claim.market,
      description: claim.description,
      estimatedLiability: claim.estimatedLiability,
      dueAtUtc: claim.dueAtUtc?.slice(0, 10) ?? null,
    };
    this.actionError.set('');
    this.editorOpen.set(true);
  }

  closeEditor(): void {
    this.editorOpen.set(false);
  }

  saveClaim(): void {
    if (!this.draft.claimantName.trim() || !this.draft.policyNumber.trim() || !this.draft.description.trim()) {
      this.actionError.set('Please complete the claimant, policy number, and description fields.');
      return;
    }
    this.saving.set(true);
    this.actionError.set('');
    const id = this.editingId();
    const operation = id ? this.api.updateClaim(id, this.draft) : this.api.createClaim(this.draft);
    operation.subscribe({
      next: (result) => {
        this.saving.set(false);
        this.editorOpen.set(false);
        this.notice.set(id ? 'Claim details updated.' : 'New claim created.');
        this.reload(result.claim.id);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.actionError.set(this.describeError(error));
      },
    });
  }

  changeStatus(event: Event): void {
    const detail = this.selected();
    if (!detail) return;
    const status = (event.target as HTMLSelectElement).value as ClaimStatus;
    this.mutate(this.api.updateStatus(detail.claim.id, status), 'Claim status updated.');
  }

  assignRepairer(): void {
    const detail = this.selected();
    if (!detail) return;
    this.mutate(
      this.api.assignRepairer(detail.claim.id, this.repairerName.trim() || null),
      'Repair partner assignment saved.',
    );
  }

  sendMessage(): void {
    const detail = this.selected();
    const body = this.messageDraft.trim();
    if (!detail || !body) return;
    this.mutate(this.api.sendMessage(detail.claim.id, body), 'Message sent.', () => {
      this.messageDraft = '';
    });
  }

  addProcess(): void {
    const detail = this.selected();
    if (!detail || !this.processName.trim()) return;
    this.mutate(
      this.api.addProcess(detail.claim.id, this.processName.trim(), this.processNotes.trim()),
      'Claim activity added.',
      () => {
        this.processName = '';
        this.processNotes = '';
      },
    );
  }

  uploadAttachment(event: Event): void {
    const detail = this.selected();
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!detail || !file) return;
    if (file.size > 25 * 1024 * 1024) {
      this.actionError.set('Attachments must be 25 MB or smaller.');
      input.value = '';
      return;
    }
    this.saving.set(true);
    this.actionError.set('');
    this.api.uploadAttachment(detail.claim.id, file).subscribe({
      next: () => {
        this.saving.set(false);
        this.notice.set('Attachment uploaded securely.');
        this.openClaim(detail.claim.id);
        this.loadClaims();
        input.value = '';
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.actionError.set(this.describeError(error));
        input.value = '';
      },
    });
  }

  downloadAttachment(attachmentId: string, fileName: string): void {
    const detail = this.selected();
    if (!detail) return;
    this.api.downloadAttachment(detail.claim.id, attachmentId).subscribe({
      next: (file) => {
        const url = URL.createObjectURL(file);
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.actionError.set(this.describeError(error)),
    });
  }

  archiveClaim(claim: ClaimListItem): void {
    if (!window.confirm(`Archive claim ${claim.claimNumber}? Its audit history will be retained.`)) return;
    this.api.archiveClaim(claim.id).subscribe({
      next: () => {
        this.notice.set(`${claim.claimNumber} archived.`);
        this.selected.set(null);
        this.reload();
      },
      error: (error: unknown) => this.actionError.set(this.describeError(error)),
    });
  }

  logout(): void {
    this.auth.logout();
  }

  clearNotice(): void {
    this.notice.set('');
  }

  closeProfile(): void {
    this.profileOpen.set(false);
  }

  statusLabel(status: ClaimStatus): string {
    return status === 'InProgress' ? 'In progress' : status;
  }

  private mutate<T>(request: Observable<T>, success: string, after?: () => void): void {
    const claimId = this.selected()?.claim.id;
    if (!claimId) return;
    this.actionError.set('');
    request.subscribe({
      next: () => {
        after?.();
        this.notice.set(success);
        this.reload(claimId);
      },
      error: (error: unknown) => this.actionError.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const body = error.error as { detail?: string; title?: string } | null;
      return body?.detail ?? body?.title ?? 'The request failed. Please try again.';
    }
    return 'The request failed. Please try again.';
  }
}
