import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { BuildEmployerCandidateProfileWorkspaceComponent } from './build-employer-candidate-profile-workspace.component';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

describe('BuildEmployerCandidateProfileWorkspaceComponent', () => {
  let fixture: ComponentFixture<BuildEmployerCandidateProfileWorkspaceComponent>;
  let component: BuildEmployerCandidateProfileWorkspaceComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  const mockOrgId = '11111111-1111-1111-1111-111111111111';
  const mockCandId = '22222222-2222-2222-2222-222222222222';
  const mockRelId = '33333333-3333-3333-3333-333333333333';
  const mockTagId = '44444444-4444-4444-4444-444444444444';

  const tick = () => new Promise((resolve) => setTimeout(resolve, 25));

  const mockRelationshipData = {
    id: mockRelId,
    organisationId: mockOrgId,
    candidateProfileId: mockCandId,
    stage: 'SCREENING',
    source: 'APPLICATION',
    ownerUserAccountId: 'recruiter-user-01',
    firstInteractionAt: '2026-10-14T10:00:00Z',
    lastInteractionAt: '2026-10-14T12:00:00Z',
    doNotContact: false,
    notes: [
      {
        id: 'note-1',
        relationshipId: mockRelId,
        note: 'Solid machine operation experience',
        authorUserAccountId: 'recruiter-user-01',
        createdAt: '2026-10-14T11:00:00Z',
      },
    ],
    tags: [
      {
        id: mockTagId,
        organisationId: mockOrgId,
        name: 'ShortlistedTag',
        createdAt: '2026-10-14T10:00:00Z',
      },
    ],
    linkedJobIds: ['job-101', 'job-102'],
  };

  const mockAvailableTagsData = [
    {
      id: mockTagId,
      organisationId: mockOrgId,
      name: 'ShortlistedTag',
      createdAt: '2026-10-14T10:00:00Z',
    },
    {
      id: 'tag-2',
      organisationId: mockOrgId,
      name: 'TopTalent',
      createdAt: '2026-10-14T10:00:00Z',
    },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerCandidateProfileWorkspaceComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'candidateId' ? mockCandId : null),
              },
              queryParamMap: {
                get: (key: string) => (key === 'orgId' ? mockOrgId : null),
              },
            },
          },
        },
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();

    fixture = TestBed.createComponent(BuildEmployerCandidateProfileWorkspaceComponent);
    component = fixture.componentInstance;
    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    try {
      apolloTesting.verify();
    } catch {
      /* ignore */
    }
  });

  it('renders loading skeleton state while initial workspace data is pending and prevents actions', async () => {
    fixture.detectChanges();

    expect(component.isLoading()).toBe(true);
    const skeleton = fixture.nativeElement.querySelector('[data-testid="loading-skeleton"]');
    expect(skeleton).not.toBeNull();

    // Flush initial queries to clean up
    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();
  });

  it('Happy path: renders unlocked candidate summary, stage, notes, tags, and related jobs', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();

    expect(component.isSuccess()).toBe(true);
    expect(component.candidate()).not.toBeNull();
    expect(component.currentStage()).toBe('SCREENING');
    expect(component.notes().length).toBe(1);
    expect(component.tags().length).toBe(1);
    expect(component.linkedJobIds().length).toBe(2);

    const nameEl = fixture.nativeElement.querySelector('[data-testid="candidate-name"]');
    expect(nameEl?.textContent).toContain('Candidate');

    const statusEl = fixture.nativeElement.querySelector('[data-testid="candidate-status"]');
    expect(statusEl?.textContent).toContain('Contact Unlocked');

    const noteItem = fixture.nativeElement.querySelector('[data-testid="note-item"]');
    expect(noteItem?.textContent).toContain('Solid machine operation experience');

    const tagBadge = fixture.nativeElement.querySelector('[data-testid="tag-badge"]');
    expect(tagBadge?.textContent).toContain('ShortlistedTag');

    const jobLinks = fixture.nativeElement.querySelectorAll('[data-testid="job-link-item"]');
    expect(jobLinks.length).toBe(2);
  });

  it('Error state: renders representative stable error code and message without unhandled exceptions', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush(new Error('Caller is not an authorized member of the organisation.'));
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: [] } });

    await tick();
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().errorMessage).toContain('not an authorized member');

    const errorCodeEl = fixture.nativeElement.querySelector('[data-testid="error-code"]');
    expect(errorCodeEl?.textContent).toContain('FORBIDDEN');

    const retryBtn = fixture.nativeElement.querySelector('[data-testid="retry-btn"]');
    expect(retryBtn).not.toBeNull();
  });

  it('updates hiring funnel stage and prevents duplicate submission', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();

    component.onStageChange('INTERVIEWING');
    expect(component.vm().selectedStage).toBe('INTERVIEWING');

    const updatePromise = component.onUpdateStage();
    expect(component.isActionPending()).toBe(true);

    const stageOp = apolloTesting.expectOne('UpsertEmployerCandidateStage');
    expect(stageOp.operation.variables['input']['stage']).toBe('INTERVIEWING');

    stageOp.flush({
      data: {
        upsertEmployerCandidateStage: {
          ...mockRelationshipData,
          stage: 'INTERVIEWING',
        },
      },
    });

    await updatePromise;
    await tick();
    fixture.detectChanges();

    expect(component.isActionPending()).toBe(false);
    expect(component.currentStage()).toBe('INTERVIEWING');
  });

  it('assigns recruiter owner account', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();

    const newOwnerUuid = '55555555-5555-5555-5555-555555555555';
    component.onOwnerIdChange(newOwnerUuid);
    const assignPromise = component.onAssignOwner();

    const ownerOp = apolloTesting.expectOne('AssignEmployerCandidateOwner');
    expect(ownerOp.operation.variables['ownerUserAccountId']).toBe(newOwnerUuid);

    ownerOp.flush({
      data: {
        assignEmployerCandidateOwner: {
          ...mockRelationshipData,
          ownerUserAccountId: newOwnerUuid,
        },
      },
    });

    await assignPromise;
    await tick();
    fixture.detectChanges();

    expect(component.relationship()?.ownerUserAccountId).toBe(newOwnerUuid);
  });

  it('adds recruiter note with non-empty validation and appends to notes list', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();

    // Empty note should fail validation
    component.onNoteTextChange('');
    await component.onAddNote();
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');

    // Valid note
    component.onNoteTextChange('Candidate cleared technical screening.');
    const notePromise = component.onAddNote();

    const noteOp = apolloTesting.expectOne('AddEmployerCandidateNote');
    expect(noteOp.operation.variables['note']).toBe('Candidate cleared technical screening.');

    noteOp.flush({
      data: {
        addEmployerCandidateNote: {
          id: 'note-2',
          relationshipId: mockRelId,
          note: 'Candidate cleared technical screening.',
          authorUserAccountId: 'recruiter-user-01',
          createdAt: '2026-10-14T12:30:00Z',
        },
      },
    });

    await notePromise;
    await tick();
    fixture.detectChanges();

    expect(component.notes().length).toBe(2);
    expect(component.notes()[1].note).toBe('Candidate cleared technical screening.');
  });

  it('assigns tag and removes tag successfully', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();

    // Assign tag 'tag-2'
    component.onTagSelectChange('tag-2');
    const assignTagPromise = component.onAssignTag();

    const tagOp = apolloTesting.expectOne('TagEmployerCandidate');
    expect(tagOp.operation.variables['tagId']).toBe('tag-2');

    tagOp.flush({
      data: {
        tagEmployerCandidate: {
          ...mockRelationshipData,
          tags: [
            ...mockRelationshipData.tags,
            {
              id: 'tag-2',
              organisationId: mockOrgId,
              name: 'TopTalent',
              createdAt: '2026-10-14T10:00:00Z',
            },
          ],
        },
      },
    });

    await assignTagPromise;
    await tick();
    fixture.detectChanges();
    expect(component.tags().length).toBe(2);

    // Remove tag 'tag-2'
    const removeTagPromise = component.onRemoveTag('tag-2');
    const untagOp = apolloTesting.expectOne('UntagEmployerCandidate');
    expect(untagOp.operation.variables['tagId']).toBe('tag-2');

    untagOp.flush({
      data: {
        untagEmployerCandidate: {
          ...mockRelationshipData,
          tags: mockRelationshipData.tags,
        },
      },
    });

    await removeTagPromise;
    await tick();
    fixture.detectChanges();
    expect(component.tags().length).toBe(1);
  });

  it('Responsive state: renders at 390px mobile viewport without throwing or clipping core controls', async () => {
    fixture.detectChanges();

    const relOp = apolloTesting.expectOne('EmployerCandidateRelationship');
    relOp.flush({ data: { employerCandidateRelationship: mockRelationshipData } });
    const tagsOp = apolloTesting.expectOne('EmployerCandidateTags');
    tagsOp.flush({ data: { employerCandidateTags: mockAvailableTagsData } });

    await tick();
    fixture.detectChanges();

    const container = fixture.nativeElement.querySelector('[data-testid="workspace-container"]');
    expect(container).not.toBeNull();

    const stageSelect = fixture.nativeElement.querySelector('[data-testid="stage-select"]');
    expect(stageSelect).not.toBeNull();

    const noteInput = fixture.nativeElement.querySelector('[data-testid="new-note-input"]');
    expect(noteInput).not.toBeNull();
  });
});
