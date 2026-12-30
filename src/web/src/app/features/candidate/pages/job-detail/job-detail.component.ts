import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, combineLatest, map, of, startWith, Subject, switchMap, tap } from 'rxjs';
import { ApplyToJobComponent } from '../../apply-to-job/apply-to-job.component';
import { JobDetailService, JobSeekerDetail } from './job-detail.service';
import { JobleuBrandComponent } from '../../../../shared/components/jobleu-brand/jobleu-brand.component';

@Component({
  selector: 'iw-job-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, ApplyToJobComponent, JobleuBrandComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './job-detail.component.html',
  styleUrl: './job-detail.component.scss',
})
export class JobDetailComponent {
  private readonly service = inject(JobDetailService);
  private readonly route = inject(ActivatedRoute);
  private readonly retryRequest = new Subject<void>();
  readonly job = signal<JobSeekerDetail | null>(null);
  readonly applicationAllowed = computed(
    () => this.job()?.availableActions.includes('APPLY') ?? false,
  );
  readonly vm = signal<'loading' | 'error' | 'success' | 'empty'>('loading');
  constructor() {
    combineLatest([this.route.paramMap, this.retryRequest.pipe(startWith(undefined))])
      .pipe(
        tap(() => {
          this.vm.set('loading');
          this.job.set(null);
        }),
        switchMap(([params]) => {
          const id = params.get('id') ?? '';
          if (!/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i.test(id))
            return of({ job: null, failed: false });
          return this.service.load(id).pipe(
            map((job) => ({ job, failed: false })),
            catchError(() => of({ job: null, failed: true })),
          );
        }),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(({ job, failed }) => {
        this.job.set(job);
        this.vm.set(failed ? 'error' : job ? 'success' : 'empty');
      });
  }
  @ViewChild('application') private application?: ElementRef<HTMLElement>;
  focusApplication(): void {
    this.application?.nativeElement.scrollIntoView({ block: 'start' });
    this.application?.nativeElement.focus({ preventScroll: true });
  }
  retry(): void {
    this.retryRequest.next();
  }
  label(value: string | null | undefined): string {
    if (!value) return 'Not specified';
    const labels: Record<string, string> = {
      Onsite: 'On-site',
      ONSITE: 'On-site',
      Remote: 'Remote',
      REMOTE: 'Remote',
      Hybrid: 'Hybrid',
      HYBRID: 'Hybrid',
      FullTime: 'Full time',
      FULL_TIME: 'Full time',
      PartTime: 'Part time',
      PART_TIME: 'Part time',
      BiWeekly: 'every two weeks',
      Monthly: 'month',
      Weekly: 'week',
      Daily: 'day',
      Hourly: 'hour',
    };
    return labels[value] ?? value.replace(/_/g, ' ').replace(/([a-z])([A-Z])/g, '$1 $2');
  }
  salary(job: JobSeekerDetail): string {
    const money = (value: number) =>
      new Intl.NumberFormat('en-IN', {
        style: 'currency',
        currency: job.currency,
        maximumFractionDigits: 0,
      }).format(value);
    const min = job.minSalary,
      max = job.maxSalary;
    if (min == null && max == null) return 'Pay not disclosed';
    const range =
      min != null && max != null
        ? min === max
          ? money(min)
          : `${money(min)} – ${money(max)}`
        : min != null
          ? `From ${money(min)}`
          : `Up to ${money(max!)}`;
    return (
      range +
      (job.payFrequency
        ? job.payFrequency === 'BiWeekly'
          ? ' every two weeks'
          : ` / ${this.label(job.payFrequency)}`
        : ' · pay period not specified')
    );
  }
  experience(job: JobSeekerDetail): string {
    const months = (value: number) =>
      value < 12
        ? `${value} ${value === 1 ? 'month' : 'months'}`
        : value % 12 === 0
          ? `${value / 12} ${value === 12 ? 'year' : 'years'}`
          : `${value} months`;
    if (job.minExperienceMonths != null && job.maxExperienceMonths != null)
      return `${months(job.minExperienceMonths)} – ${months(job.maxExperienceMonths)}`;
    if (job.minExperienceMonths != null) return `${months(job.minExperienceMonths)} or more`;
    if (job.maxExperienceMonths != null) return `Up to ${months(job.maxExperienceMonths)}`;
    return job.fresherFriendly ? 'No prior experience needed' : 'Not specified by the employer';
  }
}
