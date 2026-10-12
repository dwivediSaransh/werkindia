import { Component, inject } from '@angular/core';
import { CandidateProfileGqlService } from '../services/candidate-profile-gql.service';
import { signal } from '@angular/core';
import { ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

interface ViewModel {
  state: 'loading' | 'success' | 'error';
  profile?: any;
  error?: string;
}

@Component({
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-profile-completion-shell.component.html',
})
export class BuildCandidateProfileCompletionShellComponent {
  private readonly candidateProfileService = inject(CandidateProfileGqlService);
  readonly vm = signal<ViewModel>({
    state: 'loading',
  });

  sections = [
    { name: 'Basics', field: 'basics' },
    { name: 'Occupations', field: 'occupations' },
    { name: 'Education', field: 'education' },
    { name: 'Skills', field: 'skills' },
    { name: 'Credentials', field: 'credentials' },
    { name: 'Assets', field: 'assets' },
    { name: 'Discoverability', field: 'discoverability' },
  ];

  constructor() {
    this.candidateProfileService.watchMeCandidateProfile().subscribe({
      next: (result) => {
        if (result.loading) {
          this.vm.set({ state: 'loading' });
        } else if (result.error) {
          this.vm.set({ state: 'error', error: result.error.message });
        } else {
          this.vm.set({ state: 'success', profile: result.data?.meCandidateProfile });
        }
      },
      error: (error) => {
        this.vm.set({ state: 'error', error: error.message });
      },
    });
  }

  getCompletionPercentage(profile: any): number {
    const total = this.sections.length;
    let completed = 0;
    for (const section of this.sections) {
      if (this.isSectionComplete(section, profile)) {
        completed++;
      }
    }
    return Math.round((completed / total) * 100);
  }

  isSectionComplete(section: any, profile: any): boolean {
    const value = profile[section.field];
    return (
      value !== null &&
      value !== undefined &&
      !(Array.isArray(value) && value.length === 0) &&
      !(typeof value === 'object' && Object.keys(value).length === 0)
    );
  }
}
