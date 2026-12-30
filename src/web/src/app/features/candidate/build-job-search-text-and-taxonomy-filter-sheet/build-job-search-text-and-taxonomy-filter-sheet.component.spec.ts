import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingController, ApolloTestingModule } from 'apollo-angular/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  BuildJobSearchTextAndTaxonomyFilterSheetComponent,
  JobTaxonomySearchInput,
} from './build-job-search-text-and-taxonomy-filter-sheet.component';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';

const driverId = '00000065-0000-0000-0000-000000000000';
const drivingSpecialisationId = '00000001-0001-0000-0000-000000000000';

describe('Candidate job role filters', () => {
  let fixture: ComponentFixture<BuildJobSearchTextAndTaxonomyFilterSheetComponent>;
  let backend: ApolloTestingController;
  const context: JobTaxonomySearchInput = {
    query: 'driver',
    roleIds: [],
    specialisationIds: [],
  };

  beforeEach(() => {
    const cached = signal({ data: [], loading: false, stale: false, error: null });
    TestBed.configureTestingModule({
      imports: [ApolloTestingModule],
      providers: [
        {
          provide: TaxonomyLookupService,
          useValue: {
            roles: cached,
            specialisations: cached,
            activeRoles: signal([{ id: 101, canonicalName: 'Driver' }]),
            activeSpecialisations: signal([{ id: 4_294_967_297, name: 'Delivery driving' }]),
          },
        },
      ],
    });
    backend = TestBed.inject(ApolloTestingController);
    fixture = TestBed.createComponent(BuildJobSearchTextAndTaxonomyFilterSheetComponent);
    fixture.componentRef.setInput('context', context);
    fixture.detectChanges();
  });

  it('shows contextual counts by their search UUID and applies selected filters', async () => {
    const op = backend.expectOne('CandidateJobTaxonomyFacets');
    expect(op.operation.variables['input']).toEqual(context);
    op.flush({
      data: {
        jobSearchFacets: {
          roles: [{ key: driverId, count: 8 }],
          specialisations: [{ key: drivingSpecialisationId, count: 3 }],
        },
      },
    });
    await expect.poll(() => fixture.componentInstance.facetsLoading()).toBe(false);
    fixture.detectChanges();

    expect(fixture.componentInstance.roles()).toEqual([{ id: driverId, name: 'Driver', count: 8 }]);
    expect(fixture.componentInstance.specialisations()[0].count).toBe(3);

    const applied = vi.fn();
    fixture.componentInstance.filterChange.subscribe(applied);
    const checkboxes: NodeListOf<HTMLInputElement> =
      fixture.nativeElement.querySelectorAll('input[type=checkbox]');
    checkboxes.forEach((checkbox) => checkbox.click());
    (fixture.nativeElement.querySelector('.btn-primary') as HTMLButtonElement).click();
    expect(applied).toHaveBeenCalledWith({
      roleIds: [driverId],
      specialisationIds: [drivingSpecialisationId],
    });
    backend.verify();
  });

  it('keeps options usable without showing guessed counts after a facet failure', async () => {
    backend.expectOne('CandidateJobTaxonomyFacets').networkError(new Error('Unavailable'));
    await expect.poll(() => fixture.componentInstance.facetsError()).toBe(true);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Some filter information could not load.');
    expect(fixture.componentInstance.roles()[0].count).toBeUndefined();
    expect(fixture.nativeElement.querySelectorAll('.count')).toHaveLength(0);
    backend.verify();
  });
});
