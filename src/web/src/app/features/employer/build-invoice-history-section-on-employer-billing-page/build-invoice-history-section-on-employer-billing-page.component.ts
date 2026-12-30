import { AsyncPipe, CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input } from '@angular/core';
import { Apollo } from 'apollo-angular';
import { Observable, catchError, map, of } from 'rxjs';
import {
  BillingHistory,
  GET_BILLING_HISTORY_QUERY,
} from './build-invoice-history-section-on-employer-billing-page.operations';

type HistoryState = { status: 'loading' | 'error' } | { status: 'ready'; data: BillingHistory };

@Component({
  selector: 'app-build-invoice-history-section-on-employer-billing-page',
  templateUrl: './build-invoice-history-section-on-employer-billing-page.component.html',
  styleUrl: './build-invoice-history-section-on-employer-billing-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  imports: [AsyncPipe, CurrencyPipe, DatePipe],
})
export class BuildInvoiceHistorySectionOnEmployerBillingPageComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  readonly organisationId = input.required<string>();
  history$!: Observable<HistoryState>;

  ngOnInit(): void {
    this.history$ = this.apollo
      .watchQuery<BillingHistory, { organisationId: string }>({
        query: GET_BILLING_HISTORY_QUERY,
        variables: { organisationId: this.organisationId() },
        fetchPolicy: 'network-only',
      })
      .valueChanges.pipe(
        map((result): HistoryState => {
          if (result.loading) return { status: 'loading' };
          if (result.error || result.dataState !== 'complete') return { status: 'error' };
          return { status: 'ready', data: result.data };
        }),
        catchError(() => of<HistoryState>({ status: 'error' })),
      );
  }
}
