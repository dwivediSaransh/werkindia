import {
  Component,
  ChangeDetectionStrategy,
  inject,
  signal,
  computed,
  OnInit,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  TaxonomyLookupService,
  Skill,
} from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';

export type EducationLevelCode = 'HIGH_SCHOOL' | 'BACHELOR' | 'MASTER' | 'DOCTORATE' | string;
export type LanguageCode = 'ENGLISH' | 'HINDI' | 'SPANISH' | 'FRENCH' | 'GERMAN' | string;

export type EditorState = 'loading' | 'editor' | 'submitting' | 'success' | 'error' | 'skipped';

export interface EducationEditorViewModel {
  state: EditorState;
  educationLevelCode: EducationLevelCode | null;
  courseCode: string | null;
  fieldOfStudy: string | null;
  institution: string | null;
  completionYear: number | null;
  isHighest: boolean;
  errorMessage: string | null;
  errorCode: string | null;
}

export interface SkillEditorViewModel {
  state: EditorState;
  skillId: number | null;
  proficiency: string | null;
  experienceMonths: number | null;
  lastUsedDate: string | null; // ISO string
  errorMessage: string | null;
  errorCode: string | null;
}

export interface LanguageEditorViewModel {
  state: EditorState;
  languageCode: LanguageCode | null;
  speakingLevel: string | null;
  readingLevel: string | null;
  writingLevel: string | null;
  errorMessage: string | null;
  errorCode: string | null;
}

const UPDATE_STRUCTURED_COLLECTIONS = gql`
  mutation UpdateCandidateStructuredCollections(
    $input: UpdateCandidateStructuredCollectionsInput!
  ) {
    updateCandidateStructuredCollections(input: $input) {
      isSuccess
      errorCode
      errorMessage
    }
  }
`;

@Component({
  selector: 'app-build-candidate-education-skills-and-languages-editor',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-education-skills-and-languages-editor.component.html',
})
export class BuildCandidateEducationSkillsAndLanguagesEditorComponent implements OnInit {
  private readonly taxonomyService = inject(TaxonomyLookupService);
  private readonly apollo = inject(Apollo);

  readonly vm = signal<{
    education: EducationEditorViewModel;
    skill: SkillEditorViewModel;
    language: LanguageEditorViewModel;
  }>({
    education: {
      state: 'loading',
      educationLevelCode: null,
      courseCode: null,
      fieldOfStudy: null,
      institution: null,
      completionYear: null,
      isHighest: false,
      errorMessage: null,
      errorCode: null,
    },
    skill: {
      state: 'loading',
      skillId: null,
      proficiency: null,
      experienceMonths: null,
      lastUsedDate: null,
      errorMessage: null,
      errorCode: null,
    },
    language: {
      state: 'loading',
      languageCode: null,
      speakingLevel: null,
      readingLevel: null,
      writingLevel: null,
      errorMessage: null,
      errorCode: null,
    },
  });

  readonly educationLevels: { code: EducationLevelCode; name: string }[] = [
    { code: 'HIGH_SCHOOL', name: 'High School' },
    { code: 'BACHELOR', name: 'Bachelor' },
    { code: 'MASTER', name: 'Master' },
    { code: 'DOCTORATE', name: 'Doctorate' },
  ];

  readonly availableSkills = computed(() => this.taxonomyService.activeSkills());

  readonly availableLanguages: { code: LanguageCode; name: string }[] = [
    { code: 'ENGLISH', name: 'English' },
    { code: 'HINDI', name: 'Hindi' },
    { code: 'SPANISH', name: 'Spanish' },
    { code: 'FRENCH', name: 'French' },
    { code: 'GERMAN', name: 'German' },
  ];

  async ngOnInit(): Promise<void> {
    try {
      if (this.taxonomyService.skills().stale) {
        await this.taxonomyService.refreshSkills();
      }
      this.vm.update((v) => ({
        ...v,
        education: { ...v.education, state: 'editor' },
        skill: { ...v.skill, state: 'editor' },
        language: { ...v.language, state: 'editor' },
      }));
    } catch (err: any) {
      const msg = err?.message || 'Failed to load taxonomy';
      this.vm.update((v) => ({
        ...v,
        education: {
          ...v.education,
          state: 'error',
          errorCode: 'TAXONOMY_LOAD_FAILED',
          errorMessage: msg,
        },
        skill: {
          ...v.skill,
          state: 'error',
          errorCode: 'TAXONOMY_LOAD_FAILED',
          errorMessage: msg,
        },
        language: {
          ...v.language,
          state: 'error',
          errorCode: 'TAXONOMY_LOAD_FAILED',
          errorMessage: msg,
        },
      }));
    }
  }

  // Education section
  isEducationLevelSelected(code: EducationLevelCode | null): boolean {
    return this.vm().education.educationLevelCode === code;
  }

  selectEducationLevel(code: EducationLevelCode | null): void {
    this.vm.update((v) => ({
      ...v,
      education: {
        ...v.education,
        educationLevelCode: code,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setCourseCode(value: string): void {
    this.vm.update((v) => ({
      ...v,
      education: {
        ...v.education,
        courseCode: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setFieldOfStudy(value: string): void {
    this.vm.update((v) => ({
      ...v,
      education: {
        ...v.education,
        fieldOfStudy: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setInstitution(value: string): void {
    this.vm.update((v) => ({
      ...v,
      education: {
        ...v.education,
        institution: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setCompletionYear(year: number): void {
    this.vm.update((v) => ({
      ...v,
      education: {
        ...v.education,
        completionYear: year,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setIsHighest(value: boolean): void {
    this.vm.update((v) => ({
      ...v,
      education: {
        ...v.education,
        isHighest: value,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  skipEducation(): void {
    this.vm.update((v) => ({
      ...v,
      education: { ...v.education, state: 'skipped' },
    }));
  }

  async saveEducation(): Promise<void> {
    const current = this.vm().education;
    if (current.state === 'submitting') {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      education: { ...v.education, state: 'submitting', errorMessage: null, errorCode: null },
    }));
    try {
      const educationInput = current.educationLevelCode
        ? {
            educationLevelCode: current.educationLevelCode,
            courseCode: current.courseCode,
            fieldOfStudy: current.fieldOfStudy,
            institution: current.institution,
            completionYear: current.completionYear,
            isHighest: current.isHighest,
          }
        : undefined;

      const result = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateStructuredCollections: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_STRUCTURED_COLLECTIONS,
          variables: {
            input: {
              education: educationInput ? { addOrUpdate: [educationInput] } : undefined,
            },
          },
        }),
      );
      const payload = result.data?.updateCandidateStructuredCollections;
      if (payload && !payload.isSuccess) {
        this.vm.update((v) => ({
          ...v,
          education: {
            ...v.education,
            state: 'error',
            errorCode: payload.errorCode ?? 'VALIDATION_FAILED',
            errorMessage: payload.errorMessage ?? 'Unable to update education details',
          },
        }));
        return;
      }
      this.vm.update((v) => ({
        ...v,
        education: { ...v.education, state: 'success', errorMessage: null, errorCode: null },
      }));
    } catch (err: any) {
      const errorCode = err?.graphQLErrors?.[0]?.extensions?.code ?? 'VALIDATION_FAILED';
      this.vm.update((v) => ({
        ...v,
        education: {
          ...v.education,
          state: 'error',
          errorCode,
          errorMessage: err?.message ?? 'An unexpected error occurred',
        },
      }));
    }
  }

  // Skill section
  isSkillSelected(id: number | null): boolean {
    return this.vm().skill.skillId === id;
  }

  selectSkill(id: number | null): void {
    this.vm.update((v) => ({
      ...v,
      skill: {
        ...v.skill,
        skillId: id,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setProficiency(value: string): void {
    this.vm.update((v) => ({
      ...v,
      skill: {
        ...v.skill,
        proficiency: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setExperienceMonths(months: number): void {
    this.vm.update((v) => ({
      ...v,
      skill: {
        ...v.skill,
        experienceMonths: Math.max(0, months),
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setLastUsedDate(date: string): void {
    this.vm.update((v) => ({
      ...v,
      skill: {
        ...v.skill,
        lastUsedDate: date,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  skipSkill(): void {
    this.vm.update((v) => ({
      ...v,
      skill: { ...v.skill, state: 'skipped' },
    }));
  }

  async saveSkill(): Promise<void> {
    const current = this.vm().skill;
    if (current.state === 'submitting') {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      skill: { ...v.skill, state: 'submitting', errorMessage: null, errorCode: null },
    }));
    try {
      const skillInput = current.skillId
        ? {
            skillId: current.skillId,
            proficiency: current.proficiency,
            experienceMonths: current.experienceMonths,
            lastUsedDate: current.lastUsedDate,
          }
        : undefined;

      const result = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateStructuredCollections: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_STRUCTURED_COLLECTIONS,
          variables: {
            input: {
              skill: skillInput ? { addOrUpdate: [skillInput] } : undefined,
            },
          },
        }),
      );
      const payload = result.data?.updateCandidateStructuredCollections;
      if (payload && !payload.isSuccess) {
        this.vm.update((v) => ({
          ...v,
          skill: {
            ...v.skill,
            state: 'error',
            errorCode: payload.errorCode ?? 'VALIDATION_FAILED',
            errorMessage: payload.errorMessage ?? 'Unable to update skill details',
          },
        }));
        return;
      }
      this.vm.update((v) => ({
        ...v,
        skill: { ...v.skill, state: 'success', errorMessage: null, errorCode: null },
      }));
    } catch (err: any) {
      const errorCode = err?.graphQLErrors?.[0]?.extensions?.code ?? 'VALIDATION_FAILED';
      this.vm.update((v) => ({
        ...v,
        skill: {
          ...v.skill,
          state: 'error',
          errorCode,
          errorMessage: err?.message ?? 'An unexpected error occurred',
        },
      }));
    }
  }

  // Language section
  isLanguageSelected(code: LanguageCode | null): boolean {
    return this.vm().language.languageCode === code;
  }

  selectLanguage(code: LanguageCode | null): void {
    this.vm.update((v) => ({
      ...v,
      language: {
        ...v.language,
        languageCode: code,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setSpeakingLevel(value: string): void {
    this.vm.update((v) => ({
      ...v,
      language: {
        ...v.language,
        speakingLevel: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setReadingLevel(value: string): void {
    this.vm.update((v) => ({
      ...v,
      language: {
        ...v.language,
        readingLevel: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  setWritingLevel(value: string): void {
    this.vm.update((v) => ({
      ...v,
      language: {
        ...v.language,
        writingLevel: value.trim() || null,
        errorMessage: null,
        errorCode: null,
      },
    }));
  }

  skipLanguage(): void {
    this.vm.update((v) => ({
      ...v,
      language: { ...v.language, state: 'skipped' },
    }));
  }

  async saveLanguage(): Promise<void> {
    const current = this.vm().language;
    if (current.state === 'submitting') {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      language: { ...v.language, state: 'submitting', errorMessage: null, errorCode: null },
    }));
    try {
      const languageInput = current.languageCode
        ? {
            languageCode: current.languageCode,
            speakingLevel: current.speakingLevel,
            readingLevel: current.readingLevel,
            writingLevel: current.writingLevel,
          }
        : undefined;

      const result = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateStructuredCollections: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_STRUCTURED_COLLECTIONS,
          variables: {
            input: {
              language: languageInput ? { addOrUpdate: [languageInput] } : undefined,
            },
          },
        }),
      );
      const payload = result.data?.updateCandidateStructuredCollections;
      if (payload && !payload.isSuccess) {
        this.vm.update((v) => ({
          ...v,
          language: {
            ...v.language,
            state: 'error',
            errorCode: payload.errorCode ?? 'VALIDATION_FAILED',
            errorMessage: payload.errorMessage ?? 'Unable to update language details',
          },
        }));
        return;
      }
      this.vm.update((v) => ({
        ...v,
        language: { ...v.language, state: 'success', errorMessage: null, errorCode: null },
      }));
    } catch (err: any) {
      const errorCode = err?.graphQLErrors?.[0]?.extensions?.code ?? 'VALIDATION_FAILED';
      this.vm.update((v) => ({
        ...v,
        language: {
          ...v.language,
          state: 'error',
          errorCode,
          errorMessage: err?.message ?? 'An unexpected error occurred',
        },
      }));
    }
  }

  async onSave(): Promise<void> {
    await this.saveEducation();
    await this.saveSkill();
    await this.saveLanguage();
  }
}
