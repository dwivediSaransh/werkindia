import { DecimalPipe, TitleCasePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Apollo, gql } from 'apollo-angular';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

type EntitlementUnit = 'BOOLEAN' | 'COUNT' | 'CREDIT' | 'SEAT' | 'GB' | 'API_CALL';
type ResetCadence = 'NONE' | 'DAILY' | 'MONTHLY' | 'YEARLY' | 'BILLING_PERIOD';

interface PaidAllowance {
  entitlementDefinitionCode: string;
  unit: EntitlementUnit;
  cadence: ResetCadence;
  allowance: number | null;
  consumption: number;
  available: number | null;
}

type AllowancesState =
  { status: 'loading' } | { status: 'error' } | { status: 'ready'; balances: PaidAllowance[] };

const GET_ENTITLEMENT_BALANCES = gql`
  query GetEntitlementBalances($organisationId: UUID!) {
    getEntitlementBalances(organisationId: $organisationId) {
      entitlementDefinitionCode
      unit
      cadence
      allowance
      consumption
      available
    }
  }
`;

const ALLOWANCE_NAMES: Readonly<Record<string, string>> = {
  JOB_SLOTS: 'Job slots',
  CANDIDATE_UNLOCK: 'Candidate unlocks',
  CANDIDATE_UNLOCK_BUNDLE: 'Candidate unlock bundle',
  CONTACT_REVEALS: 'Contact reveals',
  CONTACT_REVEAL: 'Contact reveals',
};

@Component({
  selector: 'iw-paid-plan-allowances',
  standalone: true,
  imports: [DecimalPipe, TitleCasePipe],
  templateUrl: './paid-plan-allowances.component.html',
  styleUrl: './paid-plan-allowances.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaidPlanAllowancesComponent {
  private readonly apollo = inject(Apollo);
  private readonly attempt = signal(0);
  readonly organisationId = input.required<string>();

  private readonly request = computed(() => ({
    organisationId: this.organisationId(),
    attempt: this.attempt(),
  }));

  readonly state = toSignal(
    toObservable(this.request).pipe(
      switchMap(({ organisationId }) =>
        this.apollo
          .query<{ getEntitlementBalances: PaidAllowance[] }, { organisationId: string }>({
            query: GET_ENTITLEMENT_BALANCES,
            variables: { organisationId },
            fetchPolicy: 'network-only',
          })
          .pipe(
            map(({ data, error }): AllowancesState =>
              error || !data?.getEntitlementBalances
                ? { status: 'error' }
                : { status: 'ready', balances: data.getEntitlementBalances },
            ),
            catchError(() => of({ status: 'error' } as const)),
            startWith({ status: 'loading' } as const),
          ),
      ),
    ),
    { initialValue: { status: 'loading' } as const },
  );

  readonly cadenceLabels: Record<ResetCadence, string> = {
    NONE: 'Lifetime',
    DAILY: 'Today',
    MONTHLY: 'This calendar month',
    YEARLY: 'This calendar year',
    BILLING_PERIOD: 'This billing period',
  };

  readonly unitSuffix: Record<EntitlementUnit, string> = {
    BOOLEAN: '',
    COUNT: '',
    CREDIT: ' credits',
    SEAT: ' seats',
    GB: ' GB',
    API_CALL: ' API calls',
  };

  allowanceName(code: string): string {
    return ALLOWANCE_NAMES[code] ?? code.replaceAll('_', ' ');
  }

  retry(): void {
    this.attempt.update((current) => current + 1);
  }
}
