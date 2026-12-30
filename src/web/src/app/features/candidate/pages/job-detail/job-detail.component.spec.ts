import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { BehaviorSubject, Subject, of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { JobDetailComponent } from './job-detail.component';
import { JobDetailService, JobSeekerDetail } from './job-detail.service';

const id = '11111111-1111-4111-8111-111111111111';
const otherId = '22222222-2222-4222-8222-222222222222';
const detail: JobSeekerDetail = {
  id: otherId,
  jobPostingId: id,
  title: 'Delivery driver',
  organisationName: 'Example employer',
  description: 'A complete employer description.\nSecond paragraph with responsibilities.',
  primaryCity: 'Mumbai',
  primaryState: 'Maharashtra',
  currency: 'INR',
  minSalary: 22000,
  maxSalary: 28000,
  payFrequency: 'Monthly',
  workMode: 'Onsite',
  engagementMode: 'FullTime',
  fresherFriendly: false,
  minExperienceMonths: 6,
  maxExperienceMonths: 18,
  shiftType: null,
  workContext: null,
  minEducationLevelCode: null,
  courseCode: null,
  roleName: 'Driver',
  vacancyCount: 2,
  postedAt: null,
  expiresAt: null,
  hasBonus: false,
  hasIncentive: false,
  urgency: 'Normal',
  availableActions: ['APPLY'],
  match: { status: 'NOT_EVALUATED', hardBlocks: [], warnings: [], missingFields: [], reasons: [] },
};
describe('Candidate job detail route', () => {
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let load: ReturnType<typeof vi.fn>;
  beforeEach(() => {
    params = new BehaviorSubject(convertToParamMap({ id }));
    load = vi.fn().mockReturnValue(of(detail));
    TestBed.configureTestingModule({
      imports: [JobDetailComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { paramMap: params } },
        { provide: JobDetailService, useValue: { load } },
        { provide: Apollo, useValue: {} },
      ],
    });
  });
  it('loads the route ID and renders full details with the canonical application ID', () => {
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(load).toHaveBeenCalledWith(id);
    const text = f.nativeElement.textContent;
    expect(text).toContain(detail.description);
    expect(text).toContain('Mumbai');
    expect(text).toContain('22,000');
    expect(text).toContain('6 months – 18 months');
    expect(f.nativeElement.querySelector('#applicant-name-' + id)).toBeTruthy();
    expect(f.nativeElement.querySelector('.apply-bar button').textContent).toContain(
      'Apply to job',
    );
  });
  it('shows recorded hiring urgency and evaluated profile guidance', () => {
    load.mockReturnValue(
      of({
        ...detail,
        urgency: 'Urgent',
        match: {
          status: 'EVALUATED',
          hardBlocks: ['Driving licence required'],
          warnings: ['Confirm evening availability'],
          missingFields: ['Preferred working hours'],
          reasons: ['Delivery experience aligns'],
        },
      }),
    );
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Hiring urgently');
    const match = f.nativeElement.querySelector('.match-details');
    expect(match.textContent).toContain('Driving licence required');
    expect(match.textContent).toContain('Confirm evening availability');
    expect(match.textContent).toContain('Preferred working hours');
    expect(match.textContent).toContain('Delivery experience aligns');
  });
  it('shows no apply controls when that action is unavailable or match is unevaluated', () => {
    load.mockReturnValue(of({ ...detail, availableActions: ['CALL'] }));
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Applications are currently unavailable');
    expect(f.nativeElement.querySelector('iw-apply-to-job')).toBeNull();
    expect(f.nativeElement.querySelector('.apply-bar')).toBeNull();
    expect(f.nativeElement.querySelector('.match-details')).toBeNull();
  });
  it('keeps a loading state until the request completes', () => {
    const response = new Subject<JobSeekerDetail | null>();
    load.mockReturnValue(response);
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(f.componentInstance.vm()).toBe('loading');
    expect(f.nativeElement.querySelector('[role="status"]')).toBeTruthy();
    response.next(detail);
    f.detectChanges();
    expect(f.componentInstance.vm()).toBe('success');
  });
  it('distinguishes unavailable jobs from connection failures and offers retry', () => {
    load.mockReturnValueOnce(throwError(() => new Error('offline'))).mockReturnValueOnce(of(null));
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(f.componentInstance.vm()).toBe('error');
    f.nativeElement.querySelector('button').click();
    f.detectChanges();
    expect(f.componentInstance.vm()).toBe('empty');
    expect(f.nativeElement.querySelector('iw-apply-to-job')).toBeNull();
  });
  it('rejects malformed links without making an API request', () => {
    params.next(convertToParamMap({ id: 'bad-link' }));
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(load).not.toHaveBeenCalled();
    expect(f.componentInstance.vm()).toBe('empty');
  });
  it('cancels an older request when navigation changes the job ID', () => {
    const old = new Subject<JobSeekerDetail | null>();
    load.mockReturnValueOnce(old).mockReturnValueOnce(of({ ...detail, title: 'New job' }));
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    params.next(convertToParamMap({ id: otherId }));
    old.next(detail);
    f.detectChanges();
    expect(f.componentInstance.job()?.title).toBe('New job');
  });
  it('does not invent pay, experience or benefits when the employer omitted them', () => {
    load.mockReturnValue(
      of({
        ...detail,
        minSalary: null,
        maxSalary: null,
        minExperienceMonths: null,
        maxExperienceMonths: null,
      }),
    );
    const f = TestBed.createComponent(JobDetailComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Pay not disclosed');
    expect(f.nativeElement.textContent).toContain('Not specified by the employer');
    expect(f.nativeElement.textContent).not.toContain('Additional pay');
  });
});
