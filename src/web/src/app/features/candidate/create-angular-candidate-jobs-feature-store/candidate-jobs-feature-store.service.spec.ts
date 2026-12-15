import { CandidateJobsFeatureStoreService } from './candidate-jobs-feature-store.service';

describe('CandidateJobsFeatureStoreService', () => {
  let service: CandidateJobsFeatureStoreService;

  beforeEach(() => {
    service = new CandidateJobsFeatureStoreService(null as any);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
