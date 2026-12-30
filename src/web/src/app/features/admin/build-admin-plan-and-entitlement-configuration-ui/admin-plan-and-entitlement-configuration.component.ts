import { Component, ChangeDetectionStrategy, inject, signal, OnInit } from '@angular/core';
import { CommonModule, NgFor, NgIf } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';

export interface EntitlementQuotaConfig {
  featureKey: string;
  displayName: string;
  limit: number;
  resetFrequency: 'Daily' | 'Monthly' | 'Annual' | 'Never';
  enforcementMode: 'HardStop' | 'SoftNotice' | 'Paywall';
}

export interface PlanVersion {
  id: string;
  planCode: string;
  planName: string;
  versionNumber: number;
  priceInRupees: number;
  isSold: boolean;
  effectiveDate: string;
  entitlements: EntitlementQuotaConfig[];
}

export interface PlanConfigViewModel {
  loading: boolean;
  saving: boolean;
  plans: PlanVersion[];
  selectedPlan: PlanVersion | null;
  isEditingDraft: boolean;
  error: string | null;
  errorCode: string | null;
  successMessage: string | null;
}

export const CONFIGURE_PLAN_VERSION = gql`
  mutation ConfigurePlanVersion($input: ConfigurePlanVersionInput!) {
    configurePlanVersion(input: $input) {
      isSuccess
      planId
      versionNumber
      errorCode
      errorMessage
    }
  }
`;

@Component({
  selector: 'app-admin-plan-and-entitlement-configuration',
  standalone: true,
  imports: [CommonModule, NgFor, NgIf, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="admin-container">
      <header class="admin-header">
        <h1>Admin Plan & Entitlement Configuration</h1>
        <p class="subtitle">
          Configure future plan versions and quota enforcement. Sold plan versions remain strictly
          immutable.
        </p>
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
        <div class="spinner" aria-label="Loading plan configuration"></div>
        <p>Loading plans and entitlement rules...</p>
      </div>

      <div *ngIf="!vm().loading" class="content-grid">
        <!-- Plans Catalog Column -->
        <section class="section-card catalog-section">
          <h2>Plans & Versions</h2>
          <div class="plans-list">
            <div
              *ngFor="let plan of vm().plans"
              class="plan-card"
              [class.active]="vm().selectedPlan?.id === plan.id"
              (click)="onSelectPlan(plan)"
            >
              <div class="card-title-row">
                <span class="plan-name">{{ plan.planName }}</span>
                <span class="badge" [ngClass]="plan.isSold ? 'badge-sold' : 'badge-draft'">
                  {{ plan.isSold ? 'Sold (Immutable)' : 'Draft / Future' }}
                </span>
              </div>
              <div class="card-details">
                <span
                  >Code: <code>{{ plan.planCode }}</code></span
                >
                <span
                  >Version: <strong>v{{ plan.versionNumber }}</strong></span
                >
                <span
                  >Price: <strong>₹{{ plan.priceInRupees }}</strong></span
                >
              </div>
            </div>
          </div>
        </section>

        <!-- Version Editor / Details Column -->
        <section class="section-card editor-section" *ngIf="vm().selectedPlan as activePlan">
          <div class="editor-header">
            <h2>{{ activePlan.planName }} (v{{ activePlan.versionNumber }})</h2>
            <span class="badge" [ngClass]="activePlan.isSold ? 'badge-sold' : 'badge-draft'">
              {{ activePlan.isSold ? 'Sold Version (Read-Only)' : 'Configurable Draft' }}
            </span>
          </div>

          <!-- Immutability Notice -->
          <div *ngIf="activePlan.isSold" class="notice-box">
            <div class="notice-icon">
              <svg
                class="iw-svg-icon"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                stroke-width="2"
                stroke-linecap="round"
                stroke-linejoin="round"
                aria-hidden="true"
              >
                <rect width="18" height="11" x="3" y="11" rx="2" ry="2" />
                <path d="M7 11V7a5 5 0 0 1 10 0v4" />
              </svg>
            </div>
            <div class="notice-body">
              <strong>Sold Plan Version Immutability Rule:</strong>
              <p>
                Active and past subscriber contracts depend on this exact configuration. To adjust
                quotas or pricing, create a new future version.
              </p>
              <button
                type="button"
                class="btn btn-secondary btn-sm"
                [disabled]="vm().saving"
                (click)="onDraftNextVersion(activePlan)"
              >
                Draft Next Version (v{{ activePlan.versionNumber + 1 }})
              </button>
            </div>
          </div>

          <!-- Plan Basic Properties -->
          <div class="form-grid">
            <div class="form-group">
              <label for="planName">Plan Name</label>
              <input
                id="planName"
                type="text"
                [(ngModel)]="activePlan.planName"
                [disabled]="activePlan.isSold || vm().saving"
                class="form-control"
              />
            </div>

            <div class="form-group">
              <label for="planPrice">Price (INR)</label>
              <input
                id="planPrice"
                type="number"
                [(ngModel)]="activePlan.priceInRupees"
                [disabled]="activePlan.isSold || vm().saving"
                class="form-control"
              />
            </div>

            <div class="form-group">
              <label for="planVersion">Version Number</label>
              <input
                id="planVersion"
                type="number"
                [ngModel]="activePlan.versionNumber"
                disabled
                class="form-control"
              />
            </div>
          </div>

          <!-- Entitlements Table -->
          <h3>Quota Limits & Enforcement</h3>
          <div class="table-responsive">
            <table class="entitlements-table">
              <thead>
                <tr>
                  <th>Feature</th>
                  <th>Quota Limit</th>
                  <th>Reset Frequency</th>
                  <th>Enforcement Mode</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let ent of activePlan.entitlements">
                  <td>
                    <strong>{{ ent.displayName }}</strong>
                    <div class="feature-key">
                      <code>{{ ent.featureKey }}</code>
                    </div>
                  </td>
                  <td>
                    <input
                      type="number"
                      [(ngModel)]="ent.limit"
                      [disabled]="activePlan.isSold || vm().saving"
                      min="0"
                      class="form-control form-control-sm"
                    />
                  </td>
                  <td>
                    <select
                      [(ngModel)]="ent.resetFrequency"
                      [disabled]="activePlan.isSold || vm().saving"
                      class="form-control form-control-sm"
                    >
                      <option value="Daily">Daily</option>
                      <option value="Monthly">Monthly</option>
                      <option value="Annual">Annual</option>
                      <option value="Never">Never (Lifetime)</option>
                    </select>
                  </td>
                  <td>
                    <select
                      [(ngModel)]="ent.enforcementMode"
                      [disabled]="activePlan.isSold || vm().saving"
                      class="form-control form-control-sm"
                    >
                      <option value="HardStop">Hard Stop</option>
                      <option value="SoftNotice">Soft Notice</option>
                      <option value="Paywall">Paywall Prompt</option>
                    </select>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <!-- Actions -->
          <div class="editor-actions">
            <button
              type="button"
              class="btn btn-primary"
              [disabled]="activePlan.isSold || vm().saving"
              (click)="onSavePlanVersion(activePlan)"
            >
              {{ vm().saving ? 'Saving...' : 'Save Plan Configuration' }}
            </button>
            <button
              type="button"
              class="btn btn-outline"
              [disabled]="vm().saving"
              (click)="onResetForm()"
            >
              Cancel / Reload
            </button>
          </div>
        </section>
      </div>
    </div>
  `,
  styles: [
    `
      .admin-container {
        max-width: 1200px;
        margin: 0 auto;
        padding: 1rem;
        font-family:
          system-ui,
          -apple-system,
          sans-serif;
      }
      .admin-header {
        margin-bottom: 1.5rem;
      }
      .admin-header h1 {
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
        margin: 0 auto 0.5rem;
      }
      @keyframes spin {
        to {
          transform: rotate(360deg);
        }
      }
      .content-grid {
        display: grid;
        grid-template-columns: 1fr 2fr;
        gap: 1.5rem;
      }
      @media (max-width: 768px) {
        .content-grid {
          grid-template-columns: 1fr;
        }
      }
      .section-card {
        background: #fff;
        border: 1px solid #e5e7eb;
        border-radius: 8px;
        padding: 1.25rem;
        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
      }
      .section-card h2 {
        font-size: 1.15rem;
        margin-bottom: 1rem;
      }
      .section-card h3 {
        font-size: 1rem;
        margin: 1.5rem 0 0.75rem;
      }
      .plans-list {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
      }
      .plan-card {
        padding: 0.75rem;
        border: 1px solid #d1d5db;
        border-radius: 6px;
        cursor: pointer;
        transition: all 0.2s;
      }
      .plan-card:hover {
        border-color: #0284c7;
        background: #f0f9ff;
      }
      .plan-card.active {
        border-color: #0284c7;
        background: #e0f2fe;
      }
      .card-title-row {
        display: flex;
        justify-content: space-between;
        align-items: center;
        margin-bottom: 0.4rem;
      }
      .plan-name {
        font-weight: 600;
        font-size: 0.95rem;
      }
      .card-details {
        display: flex;
        flex-wrap: wrap;
        gap: 0.75rem;
        font-size: 0.8rem;
        color: #4b5563;
      }
      .badge {
        display: inline-block;
        padding: 0.2rem 0.5rem;
        font-size: 0.75rem;
        font-weight: 600;
        border-radius: 9999px;
      }
      .badge-sold {
        background: #fef3c7;
        color: #92400e;
      }
      .badge-draft {
        background: #dbeafe;
        color: #1e40af;
      }
      .editor-header {
        display: flex;
        justify-content: space-between;
        align-items: center;
        margin-bottom: 1rem;
      }
      .notice-box {
        display: flex;
        gap: 0.75rem;
        background: #fffbeb;
        border: 1px solid #fde68a;
        border-radius: 6px;
        padding: 0.75rem;
        margin-bottom: 1.25rem;
        font-size: 0.85rem;
        color: #78350f;
      }
      .notice-icon {
        font-size: 1.25rem;
      }
      .notice-body p {
        margin: 0.25rem 0 0.5rem;
      }
      .form-grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
        gap: 1rem;
        margin-bottom: 1.25rem;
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
      .form-control:disabled {
        background: #f3f4f6;
        cursor: not-allowed;
      }
      .form-control-sm {
        padding: 0.25rem 0.45rem;
        font-size: 0.8rem;
      }
      .table-responsive {
        overflow-x: auto;
        margin-bottom: 1.25rem;
      }
      .entitlements-table {
        width: 100%;
        border-collapse: collapse;
        font-size: 0.85rem;
      }
      .entitlements-table th {
        text-align: left;
        padding: 0.5rem;
        background: #f9fafb;
        border-bottom: 2px solid #e5e7eb;
        color: #4b5563;
      }
      .entitlements-table td {
        padding: 0.5rem;
        border-bottom: 1px solid #e5e7eb;
        vertical-align: middle;
      }
      .feature-key {
        font-size: 0.75rem;
        color: #6b7280;
      }
      .editor-actions {
        display: flex;
        gap: 0.75rem;
        margin-top: 1.5rem;
      }
      .btn {
        padding: 0.5rem 1rem;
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
      .btn-secondary {
        background: #4b5563;
        color: #fff;
      }
      .btn-secondary:hover:not(:disabled) {
        background: #374151;
      }
      .btn-outline {
        background: transparent;
        border-color: #d1d5db;
        color: #374151;
      }
      .btn-outline:hover:not(:disabled) {
        background: #f3f4f6;
      }
      .btn-sm {
        padding: 0.25rem 0.6rem;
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
export class AdminPlanAndEntitlementConfigurationComponent implements OnInit {
  private readonly apollo = inject(Apollo);

  readonly vm = signal<PlanConfigViewModel>({
    loading: true,
    saving: false,
    plans: [],
    selectedPlan: null,
    isEditingDraft: false,
    error: null,
    errorCode: null,
    successMessage: null,
  });

  ngOnInit(): void {
    this.loadPlans();
  }

  loadPlans(): void {
    const starterEntitlements: EntitlementQuotaConfig[] = [
      {
        featureKey: 'candidate_unlocks',
        displayName: 'Candidate Unlocks',
        limit: 5,
        resetFrequency: 'Never',
        enforcementMode: 'Paywall',
      },
      {
        featureKey: 'job_posts',
        displayName: 'Active Job Posts',
        limit: 2,
        resetFrequency: 'Monthly',
        enforcementMode: 'HardStop',
      },
      {
        featureKey: 'contact_reveals',
        displayName: 'Direct Contact Reveals',
        limit: 0,
        resetFrequency: 'Monthly',
        enforcementMode: 'Paywall',
      },
    ];

    const growthEntitlements: EntitlementQuotaConfig[] = [
      {
        featureKey: 'candidate_unlocks',
        displayName: 'Candidate Unlocks',
        limit: 50,
        resetFrequency: 'Monthly',
        enforcementMode: 'HardStop',
      },
      {
        featureKey: 'job_posts',
        displayName: 'Active Job Posts',
        limit: 10,
        resetFrequency: 'Monthly',
        enforcementMode: 'HardStop',
      },
      {
        featureKey: 'contact_reveals',
        displayName: 'Direct Contact Reveals',
        limit: 25,
        resetFrequency: 'Monthly',
        enforcementMode: 'HardStop',
      },
    ];

    const initialPlans: PlanVersion[] = [
      {
        id: 'plan-starter-v1',
        planCode: 'STARTER',
        planName: 'Starter Free',
        versionNumber: 1,
        priceInRupees: 0,
        isSold: true,
        effectiveDate: '2026-01-01T00:00:00Z',
        entitlements: starterEntitlements,
      },
      {
        id: 'plan-growth-v1',
        planCode: 'GROWTH',
        planName: 'Growth Monthly',
        versionNumber: 1,
        priceInRupees: 4999,
        isSold: true,
        effectiveDate: '2026-02-01T00:00:00Z',
        entitlements: growthEntitlements,
      },
      {
        id: 'plan-growth-v2-draft',
        planCode: 'GROWTH',
        planName: 'Growth Monthly v2 (Q4 Revision)',
        versionNumber: 2,
        priceInRupees: 5499,
        isSold: false,
        effectiveDate: '2026-11-01T00:00:00Z',
        entitlements: growthEntitlements.map((e) => ({ ...e, limit: e.limit + 10 })),
      },
    ];

    this.vm.update((s) => ({
      ...s,
      loading: false,
      plans: initialPlans,
      selectedPlan: initialPlans[0],
      error: null,
    }));
  }

  onSelectPlan(plan: PlanVersion): void {
    // Clone plan to avoid mutating list directly while editing
    const clone: PlanVersion = {
      ...plan,
      entitlements: plan.entitlements.map((e) => ({ ...e })),
    };
    this.vm.update((s) => ({
      ...s,
      selectedPlan: clone,
      error: null,
      errorCode: null,
      successMessage: null,
    }));
  }

  onDraftNextVersion(currentPlan: PlanVersion): void {
    const nextVersionNumber = currentPlan.versionNumber + 1;
    const draft: PlanVersion = {
      id: `draft-${currentPlan.planCode.toLowerCase()}-v${nextVersionNumber}`,
      planCode: currentPlan.planCode,
      planName: `${currentPlan.planName} (v${nextVersionNumber} Draft)`,
      versionNumber: nextVersionNumber,
      priceInRupees: currentPlan.priceInRupees,
      isSold: false,
      effectiveDate: new Date(Date.now() + 7 * 86400000).toISOString(),
      entitlements: currentPlan.entitlements.map((e) => ({ ...e })),
    };

    this.vm.update((s) => ({
      ...s,
      plans: [...s.plans, draft],
      selectedPlan: draft,
      isEditingDraft: true,
      successMessage: `Created configurable draft version v${nextVersionNumber}. Sold version v${currentPlan.versionNumber} remains immutable.`,
      error: null,
    }));
  }

  async onSavePlanVersion(plan: PlanVersion): Promise<void> {
    if (plan.isSold) {
      this.vm.update((s) => ({
        ...s,
        error: 'Sold plan versions are immutable. Create a new future version instead.',
        errorCode: 'VERSION_IMMUTABLE',
      }));
      return;
    }

    if (!plan.planName || plan.planName.trim().length === 0) {
      this.vm.update((s) => ({
        ...s,
        error: 'Plan name is required.',
        errorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    if (plan.priceInRupees < 0) {
      this.vm.update((s) => ({
        ...s,
        error: 'Plan price cannot be negative.',
        errorCode: 'VALIDATION_FAILED',
      }));
      return;
    }

    for (const ent of plan.entitlements) {
      if (ent.limit < 0) {
        this.vm.update((s) => ({
          ...s,
          error: `Quota limit for ${ent.displayName} cannot be negative.`,
          errorCode: 'VALIDATION_FAILED',
        }));
        return;
      }
    }

    this.vm.update((s) => ({ ...s, saving: true, error: null, successMessage: null }));

    try {
      await this.apollo
        .mutate<any>({
          mutation: CONFIGURE_PLAN_VERSION,
          variables: {
            input: {
              planId: plan.id,
              planCode: plan.planCode,
              planName: plan.planName,
              versionNumber: plan.versionNumber,
              priceInRupees: plan.priceInRupees,
              entitlements: plan.entitlements.map((e) => ({
                featureKey: e.featureKey,
                limit: e.limit,
                resetFrequency: e.resetFrequency,
                enforcementMode: e.enforcementMode,
              })),
            },
          },
        })
        .toPromise();

      this.vm.update((s) => {
        const updatedPlans = s.plans.map((p) => (p.id === plan.id ? { ...plan } : p));
        return {
          ...s,
          saving: false,
          plans: updatedPlans,
          selectedPlan: { ...plan },
          successMessage: `Plan version v${plan.versionNumber} configuration saved successfully.`,
        };
      });
    } catch (err: any) {
      const code = err?.graphQLErrors?.[0]?.extensions?.code || 'VALIDATION_FAILED';
      const message = err?.message || 'Failed to save plan configuration.';
      this.vm.update((s) => ({ ...s, saving: false, error: message, errorCode: code }));
    }
  }

  onResetForm(): void {
    this.loadPlans();
  }
}
