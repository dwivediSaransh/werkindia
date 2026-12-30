import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingController, ApolloTestingModule } from 'apollo-angular/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  BuildVacancyUrgencyAndJobLocationWizardStepComponent,
  DraftWorkLocation,
  isValidHiringRadius,
} from './build-vacancy-urgency-and-job-location-wizard-step.component';

const LOCALITY: DraftWorkLocation = {
  geographyId: '11111111-1111-1111-1111-111111111111',
  name: 'Malad, Mumbai',
  candidateRadiusKm: null,
};

const CITY: DraftWorkLocation = {
  geographyId: '22222222-2222-2222-2222-222222222222',
  name: 'Mumbai',
  candidateRadiusKm: 5,
};

describe('BuildVacancyUrgencyAndJobLocationWizardStepComponent', () => {
  let fixture: ComponentFixture<BuildVacancyUrgencyAndJobLocationWizardStepComponent>;
  let component: BuildVacancyUrgencyAndJobLocationWizardStepComponent;
  let requests: ApolloTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildVacancyUrgencyAndJobLocationWizardStepComponent, ApolloTestingModule],
    }).compileComponents();
    fixture = TestBed.createComponent(BuildVacancyUrgencyAndJobLocationWizardStepComponent);
    component = fixture.componentInstance;
    requests = TestBed.inject(ApolloTestingController);
    fixture.detectChanges();
  });

  afterEach(() => requests.verify());

  it('searches canonical locations, prevents duplicate searches, and emits a real geography ID', async () => {
    const changed = vi.fn();
    component.locations.subscribe(changed);
    component.searchText = ' Malad ';
    const searching = component.search();
    expect(component.results().loading).toBe(true);
    await component.search();
    const request = requests.expectOne('Geographies');
    expect(request.operation.variables).toEqual({ type: 'LOCALITY', search: 'Malad' });
    request.flush({
      data: {
        geographies: [
          {
            id: LOCALITY.geographyId,
            name: 'Malad',
            type: 'LOCALITY',
            parentName: 'Mumbai',
            parentId: CITY.geographyId,
            parentCode: null,
            code: null,
            latitude: null,
            longitude: null,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
      },
    });
    await searching;
    component.add(LOCALITY.geographyId);
    expect(changed).toHaveBeenCalledWith([LOCALITY]);
    fixture.componentRef.setInput('locations', [LOCALITY]);
    fixture.detectChanges();
    component.add(LOCALITY.geographyId);
    expect(changed).toHaveBeenCalledTimes(1);
  });

  it('shows a search error, retries by postal code, and renders empty results', async () => {
    component.geographyType = 'PIN';
    component.searchText = '400064';
    const failure = component.search();
    requests.expectOne('Geographies').graphqlErrors([{ message: 'Unavailable' }]);
    await failure;
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role=alert]').textContent).toContain(
      'Search again',
    );

    const retry = component.search();
    const request = requests.expectOne('Geographies');
    expect(request.operation.variables).toEqual({ type: 'PIN', search: '400064' });
    request.flush({ data: { geographies: [] } });
    await retry;
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No locations match');
  });

  it('orders the primary location and updates or removes only the selected location', () => {
    fixture.componentRef.setInput('locations', [LOCALITY, CITY]);
    fixture.detectChanges();
    const changed = vi.fn();
    component.locations.subscribe(changed);
    component.makePrimary(CITY.geographyId);
    expect(changed).toHaveBeenLastCalledWith([CITY, LOCALITY]);
    component.updateRadius(CITY.geographyId, 12.25);
    expect(changed).toHaveBeenLastCalledWith([{ ...CITY, candidateRadiusKm: 12.25 }, LOCALITY]);
    component.remove(CITY.geographyId);
    expect(changed).toHaveBeenLastCalledWith([LOCALITY]);
    expect(isValidHiringRadius(0)).toBe(false);
    expect(isValidHiringRadius(12.256)).toBe(false);
    expect(isValidHiringRadius(12.25)).toBe(true);
    expect(isValidHiringRadius(null)).toBe(true);
  });
});
