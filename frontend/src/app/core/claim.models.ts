export type ClaimStatus = 'Open' | 'InProgress' | 'Completed';

export interface ClaimListItem {
  id: string;
  claimNumber: string;
  claimantName: string;
  policyNumber: string;
  claimType: string;
  market: string;
  description: string;
  estimatedLiability: number;
  status: ClaimStatus;
  assignedRepairer: string | null;
  openedAtUtc: string;
  updatedAtUtc: string;
  dueAtUtc: string | null;
  attachmentCount: number;
  messageCount: number;
}

export interface ClaimAttachment {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedBy: string;
  uploadedAtUtc: string;
}

export interface ClaimMessage {
  id: string;
  senderName: string;
  senderRole: string;
  body: string;
  sentAtUtc: string;
}

export interface ClaimProcess {
  name: string;
  notes: string | null;
  occurredAtUtc: string;
}

export interface ClaimAudit {
  actor: string;
  action: string;
  details: string;
  occurredAtUtc: string;
}

export interface ClaimDetails {
  claim: ClaimListItem;
  processes: ClaimProcess[];
  attachments: ClaimAttachment[];
  messages: ClaimMessage[];
  auditEntries: ClaimAudit[];
}

export interface PagedClaims {
  items: ClaimListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface PartnerClaimCount {
  partnerName: string;
  openClaims: number;
}

export interface DashboardSummary {
  totalClaims: number;
  openClaims: number;
  inProgressClaims: number;
  completedClaims: number;
  attentionRequired: number;
  totalLiability: number;
  partnerClaims: PartnerClaimCount[];
}

export interface ClaimInput {
  claimantName: string;
  policyNumber: string;
  claimType: string;
  market: string;
  description: string;
  estimatedLiability: number;
  dueAtUtc: string | null;
}
