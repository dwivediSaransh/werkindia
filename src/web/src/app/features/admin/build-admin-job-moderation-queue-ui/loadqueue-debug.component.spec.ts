import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import {
  AdminJobModerationQueueComponent,
  ModerationQueueViewModel,
} from './build-admin-job-moderation-queue-ui.component';

describe('loadQueue debug', () => {
  let fixture: ComponentFixture<AdminJobModerationQueueComponent>;
  let apollo: ApolloTestingController;
  let component: AdminJobModerationQueueComponent;

  const defaultVm: ModerationQueueViewModel = {
    loading: false,
    saving: false,
    error: null,
    errorCode: null,
    successMessage: null,
    queue: null,
    selectedNode: null,
    submitting: false,
    submitError: null,
    submitErrorCode: null,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApolloTestingModule, AdminJobModerationQueueComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminJobModerationQueueComponent);
    component = fixture.componentInstance;
    apollo = TestBed.inject(ApolloTestingController);
    fixture.detectChanges();
    console.log('DEBUG_LOADING_AFTER_CREATE:', component.vm().loading);
  });

  it('debug', () => {
    console.log('DEBUG_LOADING_AFTER_TEST:', component.vm().loading);
    expect(component.vm().loading).toBe(true); // expect true because loadQueue sets loading:true and error callback may not have run
  });
});
