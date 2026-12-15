import { TestBed } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { CandidateProfileGqlService } from './candidate-profile-gql.service';

describe('CandidateProfileGqlService', () => {
  let service: CandidateProfileGqlService;
  let watchQuery: ReturnType<typeof vi.fn>;

  const mockData = {
    meCandidateProfile: {
      id: '1',
      basics: {},
      occupations: [],
      education: [],
      skills: [],
      credentials: [],
      assets: [],
      discoverability: {},
    },
  };

  beforeEach(() => {
    watchQuery = vi.fn().mockReturnValue({
      valueChanges: of({ data: mockData, loading: false }),
    });

    TestBed.configureTestingModule({
      providers: [CandidateProfileGqlService, { provide: Apollo, useValue: { watchQuery } }],
    });
    service = TestBed.inject(CandidateProfileGqlService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should watchMeCandidateProfile and return data', () => {
    let emitted: any;
    service.watchMeCandidateProfile().subscribe((result) => {
      emitted = result;
    });

    expect(watchQuery).toHaveBeenCalled();
    expect(emitted?.data).toEqual(mockData);
  });

  it('should handle error from watchQuery', () => {
    const errorObj = new Error('Network error');
    watchQuery.mockReturnValue({
      valueChanges: throwError(() => errorObj),
    });

    let caughtError: any;
    service.watchMeCandidateProfile().subscribe({
      next: () => {},
      error: (err) => {
        caughtError = err;
      },
    });

    expect(caughtError).toBe(errorObj);
  });
});
