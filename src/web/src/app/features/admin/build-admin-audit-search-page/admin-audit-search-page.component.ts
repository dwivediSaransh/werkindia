import { Component, ChangeDetectionStrategy, inject, signal, OnInit } from '@angular/core';
import { CommonModule, NgFor, NgIf } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';

export interface AdminAuditEventItem {
  id: string;
  occurredAt: string;
  action: string;
  eventType: 'Auth' | 'Admin' | 'Access' | 'Payment';
  actorMasked: string;
  organisationId: string | null;
  correlationId: string | null;
  reason: string | null;
  outcome: string;
  errorCode: string | null;
  detailsMasked: string;
}

export interface AuditSearchPageInfo {
  hasNextPage: boolean;
  endCursor: string | null;
  totalCount: number;
}

export interface AdminAuditSearchViewModel {
  loading: boolean;
  searching: boolean;
  records: AdminAuditEventItem[];
  pageInfo: AuditSearchPageInfo;
  error: string | null;
  errorCode: string | null;
  selectedEvent: AdminAuditEventItem | null;
}

export const SEARCH_ADMIN_AUDIT_EVENTS = gql`
  query SearchAdminAuditEvents(
    $correlationId: String
    $organisationId: UUID
    $eventType: String
    $fromUtc: DateTime
    $toUtc: DateTime
    $first: Int
    $after: String
  ) {
    adminAuditEvents(
      correlationId: $correlationId
      organisationId: $organisationId
      eventType: $eventType
      fromUtc: $fromUtc
      toUtc: $toUtc
      first: $first
      after: $after
    ) {
      edges {
        cursor
        node {
          id
          occurredAt
          action
          eventType
          actorMasked
          organisationId
          correlationId
          reason
          outcome
          errorCode
          detailsMasked
        }
      }
      pageInfo {
        hasNextPage
        endCursor
        totalCount
      }
    }
  }
`;

@Component({
  selector: 'app-admin-audit-search-page',
  standalone: true,
  imports: [CommonModule, NgFor, NgIf, FormsModule],
  templateUrl: './admin-audit-search-page.component.html',
  styleUrl: './admin-audit-search-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminAuditSearchPageComponent implements OnInit {
  private readonly apollo = inject(Apollo, { optional: true });

  readonly vm = signal<AdminAuditSearchViewModel>({
    loading: true,
    searching: false,
    records: [],
    pageInfo: { hasNextPage: false, endCursor: null, totalCount: 0 },
    error: null,
    errorCode: null,
    selectedEvent: null,
  });

  // Search filter criteria
  correlationIdInput = '';
  organisationIdInput = '';
  eventTypeFilter: 'All' | 'Auth' | 'Admin' | 'Access' | 'Payment' = 'All';
  fromDateInput = '';
  toDateInput = '';
  pageSize = 10;
  currentCursor: string | null = null;

  // Mock repository for offline / mock testing
  private mockAuditStore: AdminAuditEventItem[] = [];

  ngOnInit(): void {
    this.seedInitialMockData();
    this.executeSearch(null);
  }

  seedInitialMockData(): void {
    const baseDate = new Date('2026-10-24T12:00:00Z');
    this.mockAuditStore = [
      {
        id: '10000000-0000-0000-0000-000000000001',
        occurredAt: new Date(baseDate.getTime() - 1000 * 60 * 10).toISOString(),
        action: 'OTP_VERIFICATION',
        eventType: 'Auth',
        actorMasked: 'usr_****4321',
        organisationId: '00000000-0000-0000-0000-000000000001',
        correlationId: 'corr_auth_001',
        reason: 'Candidate mobile verification',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'Candidate phone: +91-******1234, OTP verified successfully',
      },
      {
        id: '10000000-0000-0000-0000-000000000002',
        occurredAt: new Date(baseDate.getTime() - 1000 * 60 * 20).toISOString(),
        action: 'ORGANISATION_VERIFICATION_DECISION',
        eventType: 'Admin',
        actorMasked: 'adm_****9999',
        organisationId: '00000000-0000-0000-0000-000000000001',
        correlationId: 'corr_adm_002',
        reason: 'Valid MCA incorporation and GSTIN',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'Approved org GSTIN: 27******1Z5',
      },
      {
        id: '10000000-0000-0000-0000-000000000003',
        occurredAt: new Date(baseDate.getTime() - 1000 * 60 * 30).toISOString(),
        action: 'CANDIDATE_CONTACT_REVEAL',
        eventType: 'Access',
        actorMasked: 'emp_****5555',
        organisationId: '00000000-0000-0000-0000-000000000002',
        correlationId: 'corr_acc_003',
        reason: 'Direct contact recruitment outreach',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'Unlocked candidate ID: can_****8888, quota deducted: 1',
      },
      {
        id: '10000000-0000-0000-0000-000000000004',
        occurredAt: new Date(baseDate.getTime() - 1000 * 60 * 40).toISOString(),
        action: 'WEBHOOK_PAYMENT_PROCESSED',
        eventType: 'Payment',
        actorMasked: 'sys_****0000',
        organisationId: '00000000-0000-0000-0000-000000000001',
        correlationId: 'corr_pay_004',
        reason: 'Monthly Growth plan renewal webhook',
        outcome: 'Success',
        errorCode: null,
        detailsMasked: 'Provider: Razorpay, txn: pay_****7777, amount: INR 4999',
      },
      {
        id: '10000000-0000-0000-0000-000000000005',
        occurredAt: new Date(baseDate.getTime() - 1000 * 60 * 50).toISOString(),
        action: 'CANDIDATE_CONTACT_REVEAL',
        eventType: 'Access',
        actorMasked: 'emp_****6666',
        organisationId: '00000000-0000-0000-0000-000000000003',
        correlationId: 'corr_acc_005',
        reason: 'Candidate blocked by employer',
        outcome: 'Failed',
        errorCode: 'FORBIDDEN',
        detailsMasked: 'Access denied: Candidate blocked organisation',
      },
    ];
  }

  setMockAuditData(records: AdminAuditEventItem[]): void {
    this.mockAuditStore = [...records];
  }

  async onSearch(): Promise<void> {
    if (this.vm().searching) {
      return; // prevent duplicate clicks / double-submit
    }

    this.currentCursor = null;
    this.executeSearch(null);
  }

  async onNextPage(): Promise<void> {
    if (this.vm().searching || !this.vm().pageInfo.hasNextPage) {
      return;
    }

    this.executeSearch(this.vm().pageInfo.endCursor);
  }

  selectEvent(event: AdminAuditEventItem): void {
    this.vm.update((v) => ({ ...v, selectedEvent: event }));
  }

  executeSearch(cursor: string | null): void {
    // 1. Validation check for contradictory input
    if (this.fromDateInput && this.toDateInput) {
      const from = new Date(this.fromDateInput).getTime();
      const to = new Date(this.toDateInput).getTime();
      if (from > to) {
        this.vm.set({
          loading: false,
          searching: false,
          records: [],
          pageInfo: { hasNextPage: false, endCursor: null, totalCount: 0 },
          error: 'Invalid filter: fromDate cannot be after toDate.',
          errorCode: 'INVALID_FILTER',
          selectedEvent: null,
        });
        return;
      }
    }

    if (cursor && !cursor.startsWith('cursor_')) {
      this.vm.set({
        loading: false,
        searching: false,
        records: [],
        pageInfo: { hasNextPage: false, endCursor: null, totalCount: 0 },
        error: 'Invalid cursor: format is unrecognized or malformed.',
        errorCode: 'INVALID_CURSOR',
        selectedEvent: null,
      });
      return;
    }

    this.vm.update((v) => ({
      ...v,
      loading: !cursor,
      searching: !!cursor,
      error: null,
      errorCode: null,
    }));

    if (!this.apollo) {
      this.executeLocalSearch(cursor);
      return;
    }

    try {
      this.apollo
        .query<any>({
          query: SEARCH_ADMIN_AUDIT_EVENTS,
          variables: {
            correlationId: this.correlationIdInput.trim() || null,
            organisationId: this.organisationIdInput.trim() || null,
            eventType: this.eventTypeFilter !== 'All' ? this.eventTypeFilter : null,
            fromUtc: this.fromDateInput ? new Date(this.fromDateInput).toISOString() : null,
            toUtc: this.toDateInput ? new Date(this.toDateInput).toISOString() : null,
            first: this.pageSize,
            after: cursor,
          },
          fetchPolicy: 'network-only',
        })
        .subscribe({
          next: (res) => {
            const data = res?.data?.adminAuditEvents;
            const records: AdminAuditEventItem[] = (data?.edges || []).map((e: any) => e.node);
            const pageInfo = data?.pageInfo || {
              hasNextPage: false,
              endCursor: null,
              totalCount: 0,
            };

            this.vm.set({
              loading: false,
              searching: false,
              records,
              pageInfo,
              error: null,
              errorCode: null,
              selectedEvent: records.length > 0 ? records[0] : null,
            });
          },
          error: (err) => {
            const code = err?.graphQLErrors?.[0]?.extensions?.code || 'FETCH_ERROR';
            this.vm.set({
              loading: false,
              searching: false,
              records: [],
              pageInfo: { hasNextPage: false, endCursor: null, totalCount: 0 },
              error: err.message || 'Failed to search audit events.',
              errorCode: String(code),
              selectedEvent: null,
            });
          },
        });
    } catch (e: any) {
      this.executeLocalSearch(cursor);
    }
  }

  private executeLocalSearch(cursor: string | null): void {
    let filtered = [...this.mockAuditStore];

    if (this.correlationIdInput.trim()) {
      filtered = filtered.filter((r) =>
        (r.correlationId || '')
          .toLowerCase()
          .includes(this.correlationIdInput.trim().toLowerCase()),
      );
    }

    if (this.organisationIdInput.trim()) {
      filtered = filtered.filter((r) =>
        (r.organisationId || '')
          .toLowerCase()
          .includes(this.organisationIdInput.trim().toLowerCase()),
      );
    }

    if (this.eventTypeFilter !== 'All') {
      filtered = filtered.filter((r) => r.eventType === this.eventTypeFilter);
    }

    if (this.fromDateInput) {
      const fromTime = new Date(this.fromDateInput).getTime();
      filtered = filtered.filter((r) => new Date(r.occurredAt).getTime() >= fromTime);
    }

    if (this.toDateInput) {
      const toTime = new Date(this.toDateInput).getTime();
      filtered = filtered.filter((r) => new Date(r.occurredAt).getTime() <= toTime);
    }

    // Stable sort: occurredAt DESC, Id ASC as deterministic tie-breaker
    filtered.sort((a, b) => {
      const diff = new Date(b.occurredAt).getTime() - new Date(a.occurredAt).getTime();
      if (diff !== 0) return diff;
      return a.id.localeCompare(b.id);
    });

    const totalCount = filtered.length;
    let startIndex = 0;
    if (cursor) {
      const cursorIndex = parseInt(cursor.replace('cursor_', ''), 10);
      if (!isNaN(cursorIndex)) {
        startIndex = cursorIndex;
      }
    }

    const paged = filtered.slice(startIndex, startIndex + this.pageSize);
    const nextIndex = startIndex + paged.length;
    const hasNextPage = nextIndex < totalCount;
    const endCursor = hasNextPage ? `cursor_${nextIndex}` : null;

    this.vm.set({
      loading: false,
      searching: false,
      records: paged,
      pageInfo: {
        hasNextPage,
        endCursor,
        totalCount,
      },
      error: null,
      errorCode: null,
      selectedEvent: paged.length > 0 ? paged[0] : null,
    });
  }
}
