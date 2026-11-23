import { TestBed } from '@angular/core/testing';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { ApplyToJobComponent } from './apply-to-job.component';
describe('Candidate application confirmation', () => {
  let component: ApplyToJobComponent;
  let backend: ApolloTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [ApolloTestingModule] });
    component = TestBed.runInInjectionContext(() => new ApplyToJobComponent());
    component.jobId = 'test-job';
    component.jobTitle = 'Driver';
    backend = TestBed.inject(ApolloTestingController);
  });
  it('requires explicit sharing confirmation and a name', async () => {
    await component.submit();
    expect(component.error()).toContain('confirm');
    expect(component.completed()).toBe(false);
    backend.expectNone('SubmitMyJobApplication');
  });
  it('submits only server-owned identity fields and suppresses double clicks', async () => {
    component.displayName = ' Synthetic tester ';
    component.consent = true;
    const first = component.submit();
    await component.submit();
    const op = backend.expectOne('SubmitMyJobApplication');
    expect(op.operation.variables).toEqual({
      jobPostingId: 'test-job',
      displayName: 'Synthetic tester',
    });
    expect(component.busy()).toBe(true);
    op.flush({
      data: {
        submitMyJobApplication: {
          success: true,
          applicationId: 'test-application',
          status: 'SUBMITTED',
          isDuplicate: false,
          errorCode: null,
          errorMessage: null,
        },
      },
    });
    await first;
    expect(component.completed()).toBe(true);
    expect(component.duplicate()).toBe(false);
    await component.submit();
    backend.expectNone('SubmitMyJobApplication');
  });
  it('shows an existing application without claiming another one was sent', async () => {
    component.displayName = 'Synthetic tester';
    component.consent = true;
    const done = component.submit();
    backend.expectOne('SubmitMyJobApplication').flush({
      data: {
        submitMyJobApplication: {
          success: true,
          applicationId: 'existing',
          status: 'SUBMITTED',
          isDuplicate: true,
          errorCode: null,
          errorMessage: null,
        },
      },
    });
    await done;
    expect(component.duplicate()).toBe(true);
    expect(component.completed()).toBe(true);
  });
});
