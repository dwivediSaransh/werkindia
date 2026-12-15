import {
  Component,
  Input,
  OnInit,
  signal,
  inject,
  ChangeDetectionStrategy,
  CUSTOM_ELEMENTS_SCHEMA,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule, Router } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { BuildStructuredJobDetailPageComponent } from '../build-structured-job-detail-page/build-structured-job-detail-page.component';

export const RESOLVE_PUBLIC_JOB = gql`
  query ResolvePublicJob($publicCode: String!) {
    publicJob(publicCode: $publicCode) {
      success
      jobPostingId
      title
      slug
      status
      isActive
      canonicalUrl
      errorCode
      errorMessage
    }
  }
`;

export interface PublicJobPayload {
  success: boolean;
  jobPostingId?: string;
  title?: string;
  slug?: string;
  status?: string;
  isActive: boolean;
  canonicalUrl?: string;
  errorCode?: string | null;
  errorMessage?: string | null;
}

@Component({
  selector: 'iw-configure-angular-app-links-universal-link-compatible-routes',
  standalone: true,
  imports: [CommonModule, RouterModule, BuildStructuredJobDetailPageComponent],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './configure-angular-app-links-universal-link-compatible-routes.component.html',
  styleUrl: './configure-angular-app-links-universal-link-compatible-routes.component.scss',
})
export class ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent implements OnInit {
  private apollo = inject(Apollo, { optional: true });
  private route = inject(ActivatedRoute, { optional: true });
  private router = inject(Router, { optional: true });

  @Input() code?: string | null;
  @Input() slug?: string | null;

  readonly vm = signal<'loading' | 'active' | 'closed' | 'error'>('loading');
  readonly publicJob = signal<PublicJobPayload | null>(null);
  readonly submitting = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly errorCode = signal<string | null>(null);

  ngOnInit(): void {
    const routeCode = this.code || this.route?.snapshot?.paramMap?.get('code');
    const routeSlug = this.slug || this.route?.snapshot?.paramMap?.get('slug');

    if (routeCode) {
      this.resolveLink(routeCode);
    } else {
      this.vm.set('loading');
      setTimeout(() => {
        if (!this.publicJob()) {
          this.errorCode.set('INVALID_LINK');
          this.errorMessage.set('No public job code specified in link');
          this.vm.set('error');
        }
      }, 0);
    }
  }

  resolveLink(code: string): void {
    this.vm.set('loading');
    this.errorMessage.set(null);
    this.errorCode.set(null);

    if (!this.apollo) {
      this.errorCode.set('SERVICE_UNAVAILABLE');
      this.errorMessage.set('Apollo service is unavailable');
      this.vm.set('error');
      return;
    }

    this.apollo
      .query<{ publicJob: PublicJobPayload }>({
        query: RESOLVE_PUBLIC_JOB,
        variables: { publicCode: code },
        fetchPolicy: 'network-only',
      })
      .pipe(
        catchError((err) => {
          const codeVal =
            err.graphQLErrors?.[0]?.extensions?.code ||
            (err.message?.includes('FORBIDDEN') ? 'FORBIDDEN' : 'LINK_RESOLUTION_FAILED');
          this.errorCode.set(codeVal);
          this.errorMessage.set(err.message || 'Failed to resolve public link');
          this.vm.set('error');
          return of(null);
        }),
      )
      .subscribe((result) => {
        if (!result) return;
        const job = result.data?.publicJob;
        if (!job || !job.success) {
          const errCode = job?.errorCode || 'JOB_NOT_FOUND';
          this.errorCode.set(errCode);
          this.errorMessage.set(job?.errorMessage || 'Public job link could not be found');
          this.vm.set('error');
          return;
        }

        this.publicJob.set(job);

        // Check if job is active or expired/closed
        if (job.isActive && job.status !== 'CLOSED' && job.status !== 'EXPIRED') {
          this.vm.set('active');
        } else {
          this.vm.set('closed');
        }
      });
  }

  onSearchSimilarJobs(): void {
    if (this.submitting() || this.vm() === 'loading') {
      return;
    }
    this.submitting.set(true);
    if (this.router) {
      this.router.navigate(['/candidate/jobs']).then(() => {
        this.submitting.set(false);
      });
    } else {
      this.submitting.set(false);
    }
  }

  retry(): void {
    const routeCode = this.code || this.route?.snapshot?.paramMap?.get('code');
    if (routeCode) {
      this.resolveLink(routeCode);
    }
  }
}
