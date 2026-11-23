import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { Apollo } from 'apollo-angular';
import { ActivatedRoute } from '@angular/router';
import { CommonModule, DatePipe } from '@angular/common';
import { map, Observable } from 'rxjs';
import {
  GET_INVOICES_QUERY,
  GetInvoicesQueryResponse,
  InvoiceItem,
} from './build-invoice-history-section-on-employer-billing-page.operations';

@Component({
  selector: 'app-build-invoice-history-section-on-employer-billing-page',
  templateUrl: './build-invoice-history-section-on-employer-billing-page.component.html',
  styleUrls: ['./build-invoice-history-section-on-employer-billing-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  imports: [CommonModule, DatePipe],
})
export class BuildInvoiceHistorySectionOnEmployerBillingPageComponent implements OnInit {
  loading$ = new Observable<boolean>();
  error$ = new Observable<Error | null>();
  invoices$ = new Observable<InvoiceItem[]>();

  constructor(
    private apollo: Apollo,
    private route: ActivatedRoute,
  ) {}

  ngOnInit(): void {
    const organisationId = this.route.snapshot.parent?.params['organisationId'];
    if (!organisationId) {
      console.error('Organisation ID not found in route');
      // We'll set up a default empty observable to avoid breaking the UI
      this.loading$ = new Observable<boolean>((observer) => {
        observer.next(false);
        observer.complete();
      });
      this.error$ = new Observable<Error | null>((observer) => {
        observer.next(new Error('Organisation ID not found'));
        observer.complete();
      });
      this.invoices$ = new Observable<InvoiceItem[]>((observer) => {
        observer.next([]);
        observer.complete();
      });
      return;
    }

    const queryResult = this.apollo.watchQuery<GetInvoicesQueryResponse>({
      query: GET_INVOICES_QUERY,
      variables: { organisationId },
    });

    this.loading$ = queryResult.valueChanges.pipe(map((result) => result.loading));
    this.error$ = queryResult.valueChanges.pipe(map((result) => result.error ?? null));
    this.invoices$ = queryResult.valueChanges.pipe(
      map((result) => {
        return (result.data?.getInvoices as InvoiceItem[]) || [];
      }),
    );
  }
}
