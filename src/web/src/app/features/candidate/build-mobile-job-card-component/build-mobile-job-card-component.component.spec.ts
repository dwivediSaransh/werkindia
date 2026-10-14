import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildMobileJobCardComponent } from './build-mobile-job-card-component.component';
import { By } from '@angular/platform-browser';

describe('BuildMobileJobCardComponent', () => {
  let component: BuildMobileJobCardComponent;
  let fixture: ComponentFixture<BuildMobileJobCardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildMobileJobCardComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildMobileJobCardComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display job title and organisation name', () => {
    const mockJob = {
      title: 'Software Engineer',
      organisationName: 'Tech Corp',
      location: 'Bangalore',
      distance: 5,
      pay: '₹10,00,000',
      workType: 'Full-time',
      postedFreshness: '2 days ago',
      verified: true,
      keyMatch: true,
    };

    component.job = mockJob;
    fixture.detectChanges();

    const titleEl = fixture.debugElement.query(By.css('mat-card-title'));
    const subtitleEl = fixture.debugElement.query(By.css('mat-card-subtitle'));

    expect(titleEl.nativeElement.textContent).toContain('Software Engineer');
    expect(subtitleEl.nativeElement.textContent).toContain('Tech Corp');
  });

  it('should display job details when provided', () => {
    const mockJob = {
      title: 'Software Engineer',
      organisationName: 'Tech Corp',
      location: 'Bangalore',
      distance: 5,
      pay: '₹10,00,000',
      workType: 'Full-time',
      postedFreshness: '2 days ago',
      verified: true,
      keyMatch: true,
    };

    component.job = mockJob;
    fixture.detectChanges();

    const locationEl = fixture.debugElement.query(By.css('.job-location'));
    const payEl = fixture.debugElement.query(By.css('.job-pay'));
    const workTypeEl = fixture.debugElement.query(By.css('.job-work-type'));
    const freshnessEl = fixture.debugElement.query(By.css('.job-posted-freshness'));

    expect(locationEl.nativeElement.textContent).toContain('Bangalore');
    expect(locationEl.nativeElement.textContent).toContain('5 km away');
    expect(payEl.nativeElement.textContent).toContain('₹10,00,000');
    expect(workTypeEl.nativeElement.textContent).toContain('Full-time');
    expect(freshnessEl.nativeElement.textContent).toContain('2 days ago');
  });

  it('should display verification badge when job is verified', () => {
    const mockJob = {
      title: 'Software Engineer',
      organisationName: 'Tech Corp',
      location: 'Bangalore',
      distance: 5,
      pay: '₹10,00,000',
      workType: 'Full-time',
      postedFreshness: '2 days ago',
      verified: true,
      keyMatch: false,
    };

    component.job = mockJob;
    fixture.detectChanges();

    const badgeEls = fixture.debugElement.queryAll(By.css('mat-badge'));
    // We expect two badges: one for verification and one for key match (but keyMatch is false, so only one badge should be present? Actually, we have two mat-badge elements in the template, but they are conditionally rendered with *ngIf. So if verified is true and keyMatch is false, we should see one badge.
    // However, note that in the template we have two mat-badge elements, each with its own *ngIf. So we should see one badge element in the DOM.
    // Let's check the number of mat-badge elements in the DOM.
    expect(badgeEls.length).toBe(1);
    // The badge should have color primary and text V
    const badgeEl = badgeEls[0];
    expect(badgeEl.attributes['color']).toBe('primary');
    expect(badgeEl.attributes['text']).toBe('V');
  });

  it('should display key match badge when job has key match', () => {
    const mockJob = {
      title: 'Software Engineer',
      organisationName: 'Tech Corp',
      location: 'Bangalore',
      distance: 5,
      pay: '₹10,00,000',
      workType: 'Full-time',
      postedFreshness: '2 days ago',
      verified: false,
      keyMatch: true,
    };

    component.job = mockJob;
    fixture.detectChanges();

    const badgeEls = fixture.debugElement.queryAll(By.css('mat-badge'));
    expect(badgeEls.length).toBe(1);
    const badgeEl = badgeEls[0];
    expect(badgeEl.attributes['color']).toBe('accent');
    expect(badgeEl.attributes['text']).toBe('Match');
  });

  it('should not display badges when job is not verified and has no key match', () => {
    const mockJob = {
      title: 'Software Engineer',
      organisationName: 'Tech Corp',
      location: 'Bangalore',
      distance: 5,
      pay: '₹10,00,000',
      workType: 'Full-time',
      postedFreshness: '2 days ago',
      verified: false,
      keyMatch: false,
    };

    component.job = mockJob;
    fixture.detectChanges();

    const badgeEls = fixture.debugElement.queryAll(By.css('mat-badge'));
    expect(badgeEls.length).toBe(0);
  });
});
