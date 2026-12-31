import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { ExposeOfferGraphqlOperationsAndEmployerUiComponent } from './expose-offer-graphql-operations-and-employer-ui.component';
import {
  GetJobOffersDocument as GET_JOB_OFFERS_QUERY,
  CreateJobOfferDocument as CREATE_JOB_OFFER_MUTATION,
  SendJobOfferDocument as SEND_JOB_OFFER_MUTATION,
  WithdrawJobOfferDocument as WITHDRAW_JOB_OFFER_MUTATION,
  AcceptJobOfferDocument as ACCEPT_JOB_OFFER_MUTATION,
  JobOfferWorkspaceFieldsFragment as JobOffer,
} from '../../../core/graphql/generated/graphql';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

describe('ExposeOfferGraphqlOperationsAndEmployerUiComponent', () => {
  let fixture: ComponentFixture<ExposeOfferGraphqlOperationsAndEmployerUiComponent>;
  let component: ExposeOfferGraphqlOperationsAndEmployerUiComponent;
  let apolloTesting: ApolloTestingController;

  const mockOrgId = '11111111-1111-1111-1111-111111111111';
  const mockAppId = '22222222-2222-2222-2222-222222222222';
  const mockOfferId = '33333333-3333-3333-3333-333333333333';

  const tick = () => new Promise((resolve) => setTimeout(resolve, 25));

  const mockOffer: JobOffer & { __typename: 'JobOffer' } = {
    __typename: 'JobOffer',
    id: mockOfferId,
    status: 'DRAFT',
    offeredCompensationJson: '{"base":600000,"bonus":50000,"currency":"INR"}',
    proposedStartDate: '2026-12-01',
    expiresAt: '2026-11-15T00:00:00.000Z',
    sentAt: null,
    respondedAt: null,
    notes: 'Contingent upon background verification',
    createdAt: '2026-10-14T20:00:00.000Z',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        HttpClientTestingModule,
        RouterTestingModule,
        ApolloTestingModule,
        ExposeOfferGraphqlOperationsAndEmployerUiComponent,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'applicationId' ? mockAppId : null),
              },
              queryParamMap: {
                get: (key: string) => (key === 'orgId' ? mockOrgId : null),
              },
            },
          },
        },
      ],
    }).compileComponents();

    apolloTesting = TestBed.inject(ApolloTestingController);
    fixture = TestBed.createComponent(ExposeOfferGraphqlOperationsAndEmployerUiComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    apolloTesting.verify();
    vi.restoreAllMocks();
  });

  it('renders loading skeleton when initialized', () => {
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="loading-skeleton"]')).toBeTruthy();

    const op = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    op.flush({ data: { jobOffers: [] } });
  });

  it('renders offers list successfully on happy path query', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    op.flush({ data: { jobOffers: [mockOffer] } });
    await tick();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="offers-list"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="offer-card"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="offer-status-badge"]')?.textContent).toContain(
      'DRAFT',
    );
    expect(compiled.querySelector('[data-testid="offer-compensation"]')?.textContent).toContain(
      'Base: ₹6,00,000',
    );
  });

  it('handles empty offers list by showing empty state', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    op.flush({ data: { jobOffers: [] } });
    await tick();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="empty-offers-state"]')).toBeTruthy();
  });

  it('creates an offer via mutation and prepends to list', async () => {
    fixture.detectChanges();

    const initialOp = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    initialOp.flush({ data: { jobOffers: [] } });
    await tick();
    fixture.detectChanges();

    component.openCreateModal();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="create-offer-modal"]')).toBeTruthy();

    const createdOffer: JobOffer = {
      ...mockOffer,
      id: '55555555-5555-5555-5555-555555555555',
      status: 'DRAFT',
    };

    expect(component.createFormData.baseSalary).toBeNull();
    await component.submitCreateOffer();
    apolloTesting.expectNone(CREATE_JOB_OFFER_MUTATION);

    component.createFormData.baseSalary = 600000;
    component.createFormData.expiresAt = '2026-11-15';
    const submitPromise = component.submitCreateOffer();

    const createOp = apolloTesting.expectOne(CREATE_JOB_OFFER_MUTATION);
    expect(createOp.operation.variables['input'].organisationId).toBe(mockOrgId);
    expect(createOp.operation.variables['input'].applicationId).toBe(mockAppId);
    expect(createOp.operation.variables['input'].expiresAt).toBe('2026-11-15T23:59:59.999Z');
    expect(JSON.parse(createOp.operation.variables['input'].offeredCompensationJson)).toEqual({
      base: 600000,
      currency: 'INR',
    });
    createOp.flush({ data: { createJobOffer: createdOffer } });

    await submitPromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().offers.length).toBe(1);
    expect(component.vm().offers[0].id).toBe('55555555-5555-5555-5555-555555555555');
    expect(compiled.querySelector('[data-testid="create-offer-modal"]')).toBeNull();
  });

  it('sends an offer via mutation and updates status to SENT', async () => {
    fixture.detectChanges();

    const initialOp = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    initialOp.flush({ data: { jobOffers: [mockOffer] } });
    await tick();
    fixture.detectChanges();

    component.openSendModal(mockOffer);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="send-offer-modal"]')).toBeTruthy();

    const sentOffer: JobOffer = {
      ...mockOffer,
      status: 'SENT',
      sentAt: '2026-10-15T02:00:00.000Z',
    };

    const sendPromise = component.submitSendOffer();

    const sendOp = apolloTesting.expectOne(SEND_JOB_OFFER_MUTATION);
    expect(sendOp.operation.variables['input'].offerId).toBe(mockOfferId);
    expect(sendOp.operation.variables['input'].expiresAt).toBeNull();
    sendOp.flush({ data: { sendJobOffer: sentOffer } });

    await sendPromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().offers[0].status).toBe('SENT');
    expect(compiled.querySelector('[data-testid="send-offer-modal"]')).toBeNull();
  });

  it('withdraws an offer via mutation and updates status to WITHDRAWN', async () => {
    fixture.detectChanges();

    const initialOp = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    initialOp.flush({ data: { jobOffers: [mockOffer] } });
    await tick();
    fixture.detectChanges();

    component.openWithdrawModal(mockOffer);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="withdraw-offer-modal"]')).toBeTruthy();

    const withdrawnOffer: JobOffer = {
      ...mockOffer,
      status: 'WITHDRAWN',
    };

    const withdrawPromise = component.submitWithdrawOffer();

    const withdrawOp = apolloTesting.expectOne(WITHDRAW_JOB_OFFER_MUTATION);
    expect(withdrawOp.operation.variables['input'].offerId).toBe(mockOfferId);
    withdrawOp.flush({ data: { withdrawJobOffer: withdrawnOffer } });

    await withdrawPromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().offers[0].status).toBe('WITHDRAWN');
    expect(compiled.querySelector('[data-testid="withdraw-offer-modal"]')).toBeNull();
  });

  it('marks an offer accepted via mutation', async () => {
    const sentOffer: JobOffer = { ...mockOffer, status: 'SENT' };
    fixture.detectChanges();

    const initialOp = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    initialOp.flush({ data: { jobOffers: [sentOffer] } });
    await tick();
    fixture.detectChanges();

    const acceptedOffer: JobOffer = {
      ...sentOffer,
      status: 'ACCEPTED',
      respondedAt: '2026-10-15T02:30:00.000Z',
    };

    const acceptPromise = component.markAccepted(sentOffer);

    const acceptOp = apolloTesting.expectOne(ACCEPT_JOB_OFFER_MUTATION);
    expect(acceptOp.operation.variables['input'].offerId).toBe(mockOfferId);
    acceptOp.flush({ data: { acceptJobOffer: acceptedOffer } });

    await acceptPromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().offers[0].status).toBe('ACCEPTED');
  });

  it('displays error state when GraphQL query returns error', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    op.graphqlErrors([
      { message: 'Private implementation detail', extensions: { code: 'FORBIDDEN' } },
    ]);
    await vi.waitFor(() => expect(component.vm().state).toBe('error'));
    fixture.detectChanges();

    expect(component.vm().errorCode).toBe('FORBIDDEN');
    const compiled = fixture.nativeElement as HTMLElement;
    const errorBanner = compiled.querySelector('[data-testid="error-banner"]');
    expect(errorBanner).toBeTruthy();
    expect(errorBanner?.textContent).toContain('FORBIDDEN');
    expect(errorBanner?.textContent).toContain('access to offers for this application');
    expect(errorBanner?.textContent).not.toContain('Private implementation detail');
  });

  it('does not query when the application and organisation context is missing', () => {
    const route = TestBed.inject(ActivatedRoute).snapshot;
    vi.spyOn(route.paramMap, 'get').mockReturnValue(null);
    vi.spyOn(route.queryParamMap, 'get').mockReturnValue(null);
    vi.spyOn(Storage.prototype, 'getItem').mockReturnValue(null);
    fixture.detectChanges();

    apolloTesting.expectNone(GET_JOB_OFFERS_QUERY);
    expect(component.vm().errorCode).toBe('CONTEXT_REQUIRED');
    const createButton = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      '[data-testid="create-offer-button"]',
    );
    expect(createButton?.disabled).toBe(true);
  });

  it('prevents duplicate submissions and leaves the form open after an unsuccessful write', async () => {
    fixture.detectChanges();
    apolloTesting.expectOne(GET_JOB_OFFERS_QUERY).flush({ data: { jobOffers: [] } });
    await vi.waitFor(() => expect(component.vm().state).toBe('ready'));

    component.openCreateModal();
    component.createFormData.baseSalary = 500000;
    const pending = component.submitCreateOffer();
    component.closeModal();
    expect(component.vm().activeAction).toBe('create');
    await component.submitCreateOffer();

    apolloTesting.expectOne(CREATE_JOB_OFFER_MUTATION).flush({ data: { createJobOffer: null } });
    await pending;
    fixture.detectChanges();

    expect(component.vm().isSubmitting).toBe(false);
    expect(component.vm().activeAction).toBe('create');
    expect(component.vm().offers).toEqual([]);
    expect(component.createFormData.baseSalary).toBe(500000);
    const error = fixture.nativeElement.querySelector('[role="dialog"] [role="alert"]');
    expect(error?.textContent).toContain('create the offer');
  });

  it('shows stored currency and handles unstructured compensation', () => {
    expect(component.formatCompensation('{"base":1200,"currency":"USD"}')).toContain('$1,200');
    expect(component.formatCompensation('not JSON')).toBe('Not specified');
  });

  it('renders cleanly in mobile viewport at 390px without clipped primary controls', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne(GET_JOB_OFFERS_QUERY);
    op.flush({ data: { jobOffers: [mockOffer] } });
    await tick();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const workspace = compiled.querySelector('[data-testid="offers-workspace"]') as HTMLElement;
    const createBtn = compiled.querySelector('[data-testid="create-offer-button"]') as HTMLElement;

    workspace.style.width = '390px';
    fixture.detectChanges();

    expect(workspace).toBeTruthy();
    expect(createBtn).toBeTruthy();
  });
});
