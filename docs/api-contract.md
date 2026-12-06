# API contract

All data routes use JSON and require an OAuth2/OIDC bearer token. Claim JSON uses camel-case fields and string `ClaimStatus` values: `Open`, `InProgress`, `Completed`. Errors use Problem Details with a `traceId`.

## Authentication and dashboard

| Method | Route | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/auth/login` | Development only | Issue a 60-minute local demo access token |
| `GET` | `/api/dashboard/summary` | Adjuster | Overall counts, attention count, active liability, and partner claim counts |
| `GET` | `/health` | Anonymous | Liveness/readiness check |

Production login is delegated to the configured OAuth2/OIDC authority; the API validates its access tokens rather than issuing production passwords/tokens.

## Claims

| Method | Route | Access | Purpose |
|---|---|---|---|
| `GET` | `/api/claims?search=&status=&newestFirst=true&page=1&pageSize=25` | Adjuster | Search/filter/sort and page active claims |
| `POST` | `/api/claims` | Adjuster | Create claim; returns `201` and claim details |
| `GET` | `/api/claims/{id}` | Adjuster | Read claim, process timeline, documents, messages, audit history |
| `PUT` | `/api/claims/{id}` | Adjuster | Update claimant, policy, type, market, description, liability, and due date |
| `PATCH` | `/api/claims/{id}/status` | Adjuster | Change lifecycle status |
| `PUT` | `/api/claims/{id}/repairer` | Adjuster | Assign/clear repair partner |
| `POST` | `/api/claims/{id}/processes` | Adjuster | Append a process/timeline entry |
| `DELETE` | `/api/claims/{id}` | Adjuster | Soft-archive and audit the claim |

Example create/update body:

```json
{
  "claimantName": "Maya Chen",
  "policyNumber": "PL-558219",
  "claimType": "Motor",
  "market": "Singapore",
  "description": "Rear impact; vehicle inspection pending.",
  "estimatedLiability": 4500,
  "dueAtUtc": "2026-12-10T00:00:00Z"
}
```

Status body: `{"status":"InProgress"}`. Assignment body: `{"repairerName":"RapidFix Auto"}` (a `null` name clears the assignment).

## Partner messages

| Method | Route | Access | Purpose |
|---|---|---|---|
| `GET` | `/api/claims/{id}/messages` | Adjuster or assigned Partner | Read conversation |
| `POST` | `/api/claims/{id}/messages` | Adjuster or assigned Partner | Append a message; body is `{"body":"Inspection booked for Thursday."}` |

Partner tokens must carry the `Partner` role and a name claim matching the assigned repairer for that claim; a mismatch is returned as `404` to avoid disclosing another partner’s claim.

## Attachments

| Method | Route | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/claims/{id}/attachments` | Adjuster | Multipart form field `file`; returns `201` attachment metadata |
| `GET` | `/api/claims/{id}/attachments/{attachmentId}` | Adjuster | Download private file bytes as an attachment |

Maximum file size is 25 MB. Supported extensions: `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`, `.pdf`, `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.mp4`, `.mov`, `.avi`.

## Response overview

- Claim list: `{ "items": [...], "totalCount": 6, "page": 1, "pageSize": 25 }`
- Claim details: `{ "claim": {...}, "processes": [...], "attachments": [...], "messages": [...], "auditEntries": [...] }`
- Dashboard: `{ "totalClaims": 6, "openClaims": 2, "inProgressClaims": 3, "completedClaims": 1, "attentionRequired": 0, "totalLiability": 41050, "partnerClaims": [...] }`

The dashboard amount is illustrative USD-normalized liability, not a multi-currency ledger.
