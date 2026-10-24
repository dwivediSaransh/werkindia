import { Component, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule, NgFor, NgIf } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { AddOnService } from './add-on.service';
import { EntitlementService } from './entitlement.service';

@Component({
  selector: 'app-build-add-on-purchase-ui',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, NgFor, NgIf],
  template: `
    <div *ngIf="vm.loading; else content">
      <div class="loading">Loading...</div>
    </div>

    <ng-template #content>
      <div *ngIf="vm.error; else normal">
        <div class="error">Error: {{ vm.error }}</div>
      </div>

      <ng-template #normal>
        <section class="add-ons-list">
          <h2>Available Add-ons</h2>
          <div *ngIf="vm.addOns.length === 0; else addOnsList">
            <p class="empty-state">No add-ons available at the moment.</p>
          </div>
          <ng-template #addOnsList>
            <div class="add-ons-grid">
              <div *ngFor="let addOn of vm.addOns" class="add-on-card">
                <h3>{{ addOn.name }}</h3>
                <p>{{ addOn.description }}</p>
                <p>Price: {{ addOn.price | currency }}</p>
                <button (click)="onPurchase(addOn.id)" [disabled]="vm.loading">Purchase</button>
              </div>
            </div>
          </ng-template>
        </section>

        <section class="entitlements-summary">
          <h2>Your Entitlements</h2>
          <div *ngIf="vm.entitlements; else emptyEntitlements">
            <div class="entitlement-item" *ngFor="let entry of entitlementEntries">
              <span>{{ entry.key }}:</span>
              <span>{{ entry.value }}</span>
            </div>
          </div>
          <ng-template #emptyEntitlements>
            <p class="empty-state">No entitlements found.</p>
          </ng-template>
        </section>
      </ng-template>
    </ng-template>
  `,
  styles: [
    `
      .add-ons-list,
      .entitlements-summary {
        margin: 1rem 0;
      }
      .add-ons-grid {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
        gap: 1rem;
      }
      .add-on-card {
        border: 1px solid #ddd;
        border-radius: 4px;
        padding: 1rem;
        text-align: center;
      }
      .add-on-card button {
        background-color: #007bff;
        color: white;
        border: none;
        padding: 0.5rem 1rem;
        border-radius: 4px;
        cursor: pointer;
      }
      .add-on-card button:disabled {
        background-color: #ccc;
        cursor: not-allowed;
      }
      .empty-state {
        text-align: center;
        color: #666;
        font-style: italic;
      }
    `,
  ],
})
export class BuildAddOnPurchaseUiComponent {
  // View model signals
  vm = {
    addOns: [] as any[],
    entitlements: {} as any,
    loading: true as boolean,
    error: null as string | null,
  };

  constructor(
    private route: ActivatedRoute,
    private addOnSvc: AddOnService,
    private entitlementSvc: EntitlementService,
  ) {}

  async ngOnInit() {
    try {
      this.vm.loading = true;
      // Fetch route parameters if needed (e.g., organisationId)
      const orgId = this.route.snapshot.paramMap.get('orgId');

      // Fetch available add-ons and entitlements
      const [addOns, entitlements] = await Promise.all([
        this.addOnSvc.getAvailableAddOns(orgId),
        this.entitlementSvc.getEntitlements(orgId),
      ]);

      this.vm.addOns = addOns;
      this.vm.entitlements = entitlements;
      this.vm.loading = false;
    } catch (err: any) {
      // Map error to stable error code if needed
      this.vm.error = err?.code || 'UNKNOWN_ERROR';
      this.vm.loading = false;
    }
  }

  async onPurchase(addOnId: string) {
    try {
      // Call the dependency IW8-240's flow to purchase the add-on
      // This would be a service call that handles the purchase and returns a result
      const orgId = this.route.snapshot.paramMap.get('orgId') || '';
      await this.addOnSvc.purchaseAddOn(orgId, addOnId);

      // After successful purchase, refresh entitlements
      const entitlements = await this.entitlementSvc.getEntitlements(orgId);
      this.vm.entitlements = entitlements;
    } catch (err: any) {
      this.vm.error = err?.code || 'UNKNOWN_ERROR';
    }
  }

  get entitlementEntries() {
    return Object.entries(this.vm.entitlements).map(([key, value]) => ({ key, value }));
  }
}
