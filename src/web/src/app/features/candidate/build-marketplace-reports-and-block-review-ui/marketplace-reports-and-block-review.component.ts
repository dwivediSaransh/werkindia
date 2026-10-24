import { Component, ChangeDetectionStrategy, inject, signal, OnInit } from '@angular/core';
import { CommonModule, NgFor, NgIf } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';

export interface MarketplaceReportItem {
  id: string;
  targetType: 'JobPosting' | 'Organisation' | 'Candidate';
  targetId: string;
  reasonCode: string;
  status: 'Submitted' | 'Open' | 'UnderReview' | 'Resolved' | 'Dismissed';
  details?: string;
  createdAt: string;
}

export interface CandidateBlockItem {
  organisationId: string;
  candidateProfileId: string;
  status: 'Active' | 'Inactive';
  reason?: string;
  updatedAt: string;
}

export interface MarketplaceReviewViewModel {
  loading: boolean;
  submitting: boolean;
  reports: MarketplaceReportItem[];
  blocks: CandidateBlockItem[];
  error: string | null;
  errorCode: string | null;
  successMessage: string | null;
}

export const REPORT_MARKETPLACE_TARGET = gql`
  mutation ReportMarketplaceTarget($input: ReportMarketplaceInput!) {
    reportMarketplaceTarget(input: $input) {
      isSuccess
      status
      errorCode
      errorMessage
    }
  }
`;

export const BLOCK_CANDIDATE = gql`
  mutation BlockCandidate($input: CandidateBlockInput!) {
    blockCandidate(input: $input) {
      isSuccess
      organisationId
      candidateProfileId
      status
      errorCode
      errorMessage
    }
  }
`;

@Component({
  selector: 'app-marketplace-reports-and-block-review',
  standalone: true,
  imports: [CommonModule, NgFor, NgIf, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="review-container">
      <header class="review-header">
        <h1>Marketplace Reports & Block Review</h1>
        <p class="subtitle">Review target history, block enforcement, and submit reports.</p>
      </header>

      <!-- Feedback / Alerts -->
      <div *ngIf="vm().error" class="alert alert-error" role="alert">
        <span class="error-code">[{{ vm().errorCode || 'ERROR' }}]</span>
        <span>{{ vm().error }}</span>
      </div>

      <div *ngIf="vm().successMessage" class="alert alert-success" role="status">
        <span>{{ vm().successMessage }}</span>
      </div>

      <!-- Loading State -->
      <div *ngIf="vm().loading" class="loading-state">
        <div class="spinner" aria-label="Loading review queue"></div>
        <p>Loading reports and block rules...</p>
      </div>

      <div *ngIf="!vm().loading" class="content-grid">
        <!-- Reports Queue Section -->
        <section class="section-card reports-section">
          <h2>Report Queue & Target History</h2>

          <div *ngIf="vm().reports.length === 0" class="empty-state">
            <p>No active marketplace reports in the review queue.</p>
          </div>

          <div *ngIf="vm().reports.length > 0" class="reports-list">
            <div *ngFor="let report of vm().reports" class="report-card">
              <div class="card-header">
                <span class="badge badge-target">{{ report.targetType }}</span>
                <span class="badge" [ngClass]="'badge-' + report.status.toLowerCase()">{{
                  report.status
                }}</span>
              </div>
              <div class="card-body">
                <p>
                  <strong>Target ID:</strong> <code>{{ maskId(report.targetId) }}</code>
                </p>
                <p><strong>Reason:</strong> {{ report.reasonCode }}</p>
                <p *ngIf="report.details" class="details-text">{{ report.details }}</p>
                <small class="timestamp">{{ report.createdAt | date: 'short' }}</small>
              </div>
            </div>
          </div>

          <!-- Quick Report Submission Form -->
          <div class="form-panel">
            <h3>Submit Marketplace Report</h3>
            <div class="form-group">
              <label for="targetType">Target Type</label>
              <select id="targetType" [(ngModel)]="newReportTargetType" class="form-control">
                <option value="JobPosting">Job Posting</option>
                <option value="Organisation">Organisation</option>
                <option value="Candidate">Candidate</option>
              </select>
            </div>
            <div class="form-group">
              <label for="targetId">Target ID</label>
              <input
                id="targetId"
                type="text"
                [(ngModel)]="newReportTargetId"
                placeholder="Entity GUID"
                class="form-control"
              />
            </div>
            <div class="form-group">
              <label for="reasonCode">Reason Code</label>
              <input
                id="reasonCode"
                type="text"
                [(ngModel)]="newReportReasonCode"
                placeholder="FRAUD, HARASSMENT, SPAM"
                class="form-control"
              />
            </div>
            <div class="form-group">
              <label for="details">Details</label>
              <textarea
                id="details"
                [(ngModel)]="newReportDetails"
                rows="2"
                class="form-control"
              ></textarea>
            </div>
            <button
              type="button"
              class="btn btn-primary"
              [disabled]="vm().submitting || !newReportTargetId || !newReportReasonCode"
              (click)="onReportSubmit()"
            >
              {{ vm().submitting ? 'Submitting...' : 'Submit Report' }}
            </button>
          </div>
        </section>

        <!-- Block Enforcement Section -->
        <section class="section-card blocks-section">
          <h2>Candidate & Organisation Blocks</h2>

          <div *ngIf="vm().blocks.length === 0" class="empty-state">
            <p>No candidate-organisation blocks configured.</p>
          </div>

          <div *ngIf="vm().blocks.length > 0" class="blocks-list">
            <div *ngFor="let block of vm().blocks" class="block-card">
              <div class="card-header">
                <span
                  class="badge"
                  [ngClass]="block.status === 'Active' ? 'badge-error' : 'badge-neutral'"
                >
                  {{ block.status }}
                </span>
                <small class="timestamp">{{ block.updatedAt | date: 'short' }}</small>
              </div>
              <div class="card-body">
                <p>
                  <strong>Candidate:</strong> <code>{{ maskId(block.candidateProfileId) }}</code>
                </p>
                <p>
                  <strong>Organisation:</strong> <code>{{ maskId(block.organisationId) }}</code>
                </p>
                <p *ngIf="block.reason"><strong>Reason:</strong> {{ block.reason }}</p>
              </div>
              <div class="card-actions">
                <button
                  type="button"
                  class="btn btn-sm"
                  [ngClass]="
                    block.status === 'Active' ? 'btn-outline-success' : 'btn-outline-danger'
                  "
                  [disabled]="vm().submitting"
                  (click)="onToggleBlock(block)"
                >
                  {{ block.status === 'Active' ? 'Unblock' : 'Block' }}
                </button>
              </div>
            </div>
          </div>

          <!-- Add / Update Block Form -->
          <div class="form-panel">
            <h3>Manage Block Boundary</h3>
            <div class="form-group">
              <label for="blockOrgId">Organisation ID</label>
              <input
                id="blockOrgId"
                type="text"
                [(ngModel)]="newBlockOrgId"
                placeholder="Org GUID"
                class="form-control"
              />
            </div>
            <div class="form-group">
              <label for="blockCandidateId">Candidate Profile ID</label>
              <input
                id="blockCandidateId"
                type="text"
                [(ngModel)]="newBlockCandidateId"
                placeholder="Candidate Profile GUID"
                class="form-control"
              />
            </div>
            <div class="form-group">
              <label for="blockReason">Reason</label>
              <input
                id="blockReason"
                type="text"
                [(ngModel)]="newBlockReason"
                placeholder="Mutual safety request"
                class="form-control"
              />
            </div>
            <div class="button-row">
              <button
                type="button"
                class="btn btn-danger"
                [disabled]="vm().submitting || !newBlockOrgId || !newBlockCandidateId"
                (click)="onApplyBlock('Block')"
              >
                Enforce Block
              </button>
              <button
                type="button"
                class="btn btn-secondary"
                [disabled]="vm().submitting || !newBlockOrgId || !newBlockCandidateId"
                (click)="onApplyBlock('Unblock')"
              >
                Remove Block
              </button>
            </div>
          </div>
        </section>
      </div>
    </div>
  `,
  styles: [
    `
      .review-container {
        max-width: 1200px;
        margin: 0 auto;
        padding: 1rem;
        font-family:
          system-ui,
          -apple-system,
          sans-serif;
      }
      .review-header {
        margin-bottom: 1.5rem;
      }
      .review-header h1 {
        font-size: 1.5rem;
        margin-bottom: 0.25rem;
      }
      .subtitle {
        color: #666;
        font-size: 0.9rem;
      }
      .alert {
        padding: 0.75rem 1rem;
        border-radius: 4px;
        margin-bottom: 1rem;
        font-size: 0.9rem;
      }
      .alert-error {
        background-color: #fee2e2;
        color: #991b1b;
        border: 1px solid #f87171;
      }
      .alert-success {
        background-color: #dcfce7;
        color: #166534;
        border: 1px solid #86efac;
      }
      .error-code {
        font-weight: 700;
        margin-right: 0.5rem;
      }
      .loading-state {
        text-align: center;
        padding: 2rem;
        color: #555;
      }
      .spinner {
        width: 32px;
        height: 32px;
        border: 4px solid #ddd;
        border-top-color: #0284c7;
        border-radius: 50%;
        animation: spin 0.8s linear infinite;
        margin: 0 auto 1rem;
      }
      @keyframes spin {
        to {
          transform: rotate(360deg);
        }
      }
      .content-grid {
        display: grid;
        grid-template-columns: 1fr;
        gap: 1.5rem;
      }
      @media (min-width: 768px) {
        .content-grid {
          grid-template-columns: 1fr 1fr;
        }
      }
      .section-card {
        background: #ffffff;
        border: 1px solid #e5e7eb;
        border-radius: 8px;
        padding: 1.25rem;
        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
      }
      .section-card h2 {
        font-size: 1.2rem;
        margin-bottom: 1rem;
        border-bottom: 1px solid #f3f4f6;
        padding-bottom: 0.5rem;
      }
      .empty-state {
        text-align: center;
        color: #6b7280;
        padding: 1.5rem;
        font-style: italic;
      }
      .reports-list,
      .blocks-list {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
        margin-bottom: 1.5rem;
        max-height: 380px;
        overflow-y: auto;
      }
      .report-card,
      .block-card {
        border: 1px solid #e5e7eb;
        border-radius: 6px;
        padding: 0.85rem;
        background: #fafafa;
      }
      .card-header {
        display: flex;
        justify-content: space-between;
        align-items: center;
        margin-bottom: 0.5rem;
      }
      .card-body p {
        margin: 0.2rem 0;
        font-size: 0.85rem;
      }
      .badge {
        display: inline-block;
        padding: 0.2rem 0.5rem;
        border-radius: 9999px;
        font-size: 0.75rem;
        font-weight: 600;
      }
      .badge-target {
        background: #e0f2fe;
        color: #0369a1;
      }
      .badge-submitted {
        background: #fef3c7;
        color: #92400e;
      }
      .badge-open {
        background: #fee2e2;
        color: #991b1b;
      }
      .badge-resolved {
        background: #dcfce7;
        color: #166534;
      }
      .badge-dismissed {
        background: #f3f4f6;
        color: #374151;
      }
      .badge-error {
        background: #fee2e2;
        color: #991b1b;
      }
      .badge-neutral {
        background: #f3f4f6;
        color: #4b5563;
      }
      .timestamp {
        font-size: 0.75rem;
        color: #9ca3af;
      }
      .form-panel {
        margin-top: 1rem;
        padding-top: 1rem;
        border-top: 1px dashed #d1d5db;
      }
      .form-panel h3 {
        font-size: 1rem;
        margin-bottom: 0.75rem;
      }
      .form-group {
        margin-bottom: 0.75rem;
      }
      .form-group label {
        display: block;
        font-size: 0.8rem;
        font-weight: 600;
        margin-bottom: 0.25rem;
        color: #374151;
      }
      .form-control {
        width: 100%;
        padding: 0.45rem 0.65rem;
        border: 1px solid #d1d5db;
        border-radius: 4px;
        font-size: 0.85rem;
        box-sizing: border-box;
      }
      .button-row {
        display: flex;
        gap: 0.5rem;
      }
      .btn {
        padding: 0.45rem 0.85rem;
        border-radius: 4px;
        font-size: 0.85rem;
        font-weight: 600;
        cursor: pointer;
        border: 1px solid transparent;
        transition: all 0.2s;
      }
      .btn:disabled {
        opacity: 0.6;
        cursor: not-allowed;
      }
      .btn-primary {
        background: #0284c7;
        color: #fff;
      }
      .btn-primary:hover:not(:disabled) {
        background: #0369a1;
      }
      .btn-danger {
        background: #dc2626;
        color: #fff;
      }
      .btn-danger:hover:not(:disabled) {
        background: #b91c1c;
      }
      .btn-secondary {
        background: #4b5563;
        color: #fff;
      }
      .btn-secondary:hover:not(:disabled) {
        background: #374151;
      }
      .btn-outline-danger {
        background: transparent;
        border-color: #dc2626;
        color: #dc2626;
      }
      .btn-outline-success {
        background: transparent;
        border-color: #16a34a;
        color: #16a34a;
      }
      .btn-sm {
        padding: 0.2rem 0.5rem;
        font-size: 0.75rem;
      }
      code {
        font-family: monospace;
        background: #e5e7eb;
        padding: 0.1rem 0.3rem;
        border-radius: 3px;
      }
    `,
  ],
})
export class MarketplaceReportsAndBlockReviewComponent implements OnInit {
  private readonly apollo = inject(Apollo);

  readonly vm = signal<MarketplaceReviewViewModel>({
    loading: true,
    submitting: false,
    reports: [],
    blocks: [],
    error: null,
    errorCode: null,
    successMessage: null,
  });

  newReportTargetType: 'JobPosting' | 'Organisation' | 'Candidate' = 'JobPosting';
  newReportTargetId = '';
  newReportReasonCode = '';
  newReportDetails = '';

  newBlockOrgId = '';
  newBlockCandidateId = '';
  newBlockReason = '';

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.vm.update((s) => ({
      ...s,
      loading: false,
      error: null,
      reports: [
        {
          id: 'rep-001',
          targetType: 'JobPosting',
          targetId: 'a1b2c3d4-e5f6-7890-abcd-ef1234567890',
          reasonCode: 'FRAUD',
          status: 'Submitted',
          details: 'Suspicious compensation promised without clear responsibilities.',
          createdAt: new Date().toISOString(),
        },
      ],
      blocks: [
        {
          organisationId: '00000000-0000-0000-0000-000000000001',
          candidateProfileId: '11111111-1111-1111-1111-111111111111',
          status: 'Active',
          reason: 'Applicant requested mutual privacy boundary.',
          updatedAt: new Date().toISOString(),
        },
      ],
    }));
  }

  async onReportSubmit(): Promise<void> {
    if (!this.newReportTargetId || !this.newReportReasonCode) {
      this.vm.update((s) => ({
        ...s,
        error: 'Target ID and Reason Code are required.',
        errorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    this.vm.update((s) => ({ ...s, submitting: true, error: null, successMessage: null }));

    try {
      const result = await this.apollo
        .mutate<any>({
          mutation: REPORT_MARKETPLACE_TARGET,
          variables: {
            input: {
              targetType: this.newReportTargetType,
              targetId: this.newReportTargetId,
              reasonCode: this.newReportReasonCode,
              details: this.newReportDetails || null,
            },
          },
        })
        .toPromise();

      const created: MarketplaceReportItem = {
        id: 'rep-' + Date.now().toString(36),
        targetType: this.newReportTargetType,
        targetId: this.newReportTargetId,
        reasonCode: this.newReportReasonCode,
        details: this.newReportDetails,
        status: 'Submitted',
        createdAt: new Date().toISOString(),
      };

      this.vm.update((s) => ({
        ...s,
        submitting: false,
        reports: [created, ...s.reports],
        successMessage: 'Report successfully submitted for moderation.',
      }));

      this.newReportTargetId = '';
      this.newReportReasonCode = '';
      this.newReportDetails = '';
    } catch (err: any) {
      const code = err?.graphQLErrors?.[0]?.extensions?.code || 'VALIDATION_FAILED';
      const message = err?.message || 'Failed to submit report.';
      this.vm.update((s) => ({ ...s, submitting: false, error: message, errorCode: code }));
    }
  }

  async onToggleBlock(block: CandidateBlockItem): Promise<void> {
    const nextAction = block.status === 'Active' ? 'Unblock' : 'Block';
    await this.applyBlockInternal(
      block.organisationId,
      block.candidateProfileId,
      nextAction,
      block.reason || '',
    );
  }

  async onApplyBlock(action: 'Block' | 'Unblock'): Promise<void> {
    if (!this.newBlockOrgId || !this.newBlockCandidateId) {
      this.vm.update((s) => ({
        ...s,
        error: 'Organisation ID and Candidate ID are required.',
        errorCode: 'VALIDATION_FAILED',
      }));
      return;
    }
    await this.applyBlockInternal(
      this.newBlockOrgId,
      this.newBlockCandidateId,
      action,
      this.newBlockReason,
    );
  }

  private async applyBlockInternal(
    orgId: string,
    candidateId: string,
    action: 'Block' | 'Unblock',
    reason: string,
  ): Promise<void> {
    this.vm.update((s) => ({ ...s, submitting: true, error: null, successMessage: null }));

    try {
      await this.apollo
        .mutate<any>({
          mutation: BLOCK_CANDIDATE,
          variables: {
            input: {
              organisationId: orgId,
              candidateProfileId: candidateId,
              action: action,
              reason: reason || null,
            },
          },
        })
        .toPromise();

      const newStatus = action === 'Block' ? 'Active' : 'Inactive';
      this.vm.update((s) => {
        const existing = s.blocks.find(
          (b) => b.organisationId === orgId && b.candidateProfileId === candidateId,
        );
        let updatedBlocks: CandidateBlockItem[];
        if (existing) {
          updatedBlocks = s.blocks.map((b) =>
            b === existing ? { ...b, status: newStatus, updatedAt: new Date().toISOString() } : b,
          );
        } else {
          updatedBlocks = [
            {
              organisationId: orgId,
              candidateProfileId: candidateId,
              status: newStatus,
              reason,
              updatedAt: new Date().toISOString(),
            },
            ...s.blocks,
          ];
        }
        return {
          ...s,
          submitting: false,
          blocks: updatedBlocks,
          successMessage: `Candidate block successfully ${action.toLowerCase()}ed.`,
        };
      });

      this.newBlockOrgId = '';
      this.newBlockCandidateId = '';
      this.newBlockReason = '';
    } catch (err: any) {
      const code = err?.graphQLErrors?.[0]?.extensions?.code || 'ACTION_NOT_ALLOWED';
      const message = err?.message || 'Block operation failed.';
      this.vm.update((s) => ({ ...s, submitting: false, error: message, errorCode: code }));
    }
  }

  maskId(id: string): string {
    if (!id || id.length < 8) return id || '—';
    return id.substring(0, 8) + '…';
  }
}
