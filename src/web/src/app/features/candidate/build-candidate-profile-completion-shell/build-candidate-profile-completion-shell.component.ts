import { Component, inject, signal, ChangeDetectionStrategy, DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  CandidateProfileGqlService,
  CandidateProfileView,
} from '../services/candidate-profile-gql.service';

@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-profile-completion-shell.component.html',
})
export class BuildCandidateProfileCompletionShellComponent {
  private readonly service = inject(CandidateProfileGqlService);
  private readonly apollo = inject(Apollo);
  private readonly destroyRef = inject(DestroyRef);
  readonly vm = signal<{
    state: 'loading' | 'success' | 'error' | 'empty';
    profile?: CandidateProfileView;
    error?: string;
  }>({ state: 'loading' });
  readonly score = signal(0);
  readonly name = signal('');
  readonly saving = signal(false);
  readonly sections = [
    { name: 'Occupations', field: 'occupations', route: 'occupations' },
    { name: 'Education, skills and languages', field: 'educations', route: 'education' },
    { name: 'Credentials, assets and preferences', field: 'credentials', route: 'preferences' },
    { name: 'Privacy and discoverability', field: 'discoverabilityStatus', route: 'privacy' },
  ];
  constructor() {
    this.load();
  }
  load() {
    this.service
      .watchMeCandidateProfile()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          if (result.dataState !== 'complete') return;
          const payload = result.data?.meCandidateProfile;
          if (payload?.isSuccess && payload.profile) {
            this.name.set(payload.profile.displayName ?? '');
            this.score.set(payload.completionScore);
            this.vm.set({ state: 'success', profile: payload.profile });
          } else if (payload?.errorCode === 'CANDIDATE_PROFILE_NOT_FOUND')
            this.vm.set({ state: 'empty' });
          else
            this.vm.set({
              state: 'error',
              error: payload?.errorMessage ?? 'Unable to load profile. Please try again.',
            });
        },
        error: () =>
          this.vm.set({ state: 'error', error: 'Unable to load profile. Please try again.' }),
      });
  }
  async saveBasics() {
    if (this.saving()) return;
    const displayName = this.name().trim();
    if (!displayName || displayName.length > 100) {
      this.vm.update((v) => ({ ...v, error: 'Enter your name (up to 100 characters).' }));
      return;
    }
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.apollo.mutate({
          mutation: gql`
            mutation StartMyCandidateProfile($displayName: String!) {
              startMyCandidateProfile(displayName: $displayName)
            }
          `,
          variables: { displayName },
        }),
      );
      const result = await firstValueFrom(this.service.load());
      const payload = result.data?.meCandidateProfile;
      if (!payload?.isSuccess || !payload.profile) throw new Error();
      this.score.set(payload.completionScore);
      this.vm.set({ state: 'success', profile: payload.profile });
    } catch {
      this.vm.update((v) => ({ ...v, error: 'Unable to save your name. Please try again.' }));
    } finally {
      this.saving.set(false);
    }
  }
  getCompletionPercentage(): number {
    return this.score();
  }
  isSectionComplete(section: { field: string }, profile: CandidateProfileView): boolean {
    const value = profile[section.field as keyof CandidateProfileView];
    return Array.isArray(value) ? value.length > 0 : !!value;
  }
}
