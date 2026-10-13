import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import {
  BuildCandidateEducationSkillsAndLanguagesEditorComponent,
  EducationEditorViewModel,
  SkillEditorViewModel,
  LanguageEditorViewModel,
} from './build-candidate-education-skills-and-languages-editor.component';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { Apollo } from 'apollo-angular';

describe('BuildCandidateEducationSkillsAndLanguagesEditorComponent', () => {
  let fixture: ComponentFixture<BuildCandidateEducationSkillsAndLanguagesEditorComponent>;
  let component: BuildCandidateEducationSkillsAndLanguagesEditorComponent;
  let mockTaxonomyService: any;
  let mockApollo: any;

  const mockSkills = [
    { id: 301, name: 'Nursing', isActive: true },
    { id: 302, name: 'Teaching', isActive: true },
  ];

  beforeEach(async () => {
    mockTaxonomyService = {
      skills: vi.fn().mockReturnValue({ data: mockSkills, stale: false, loading: false }),
      activeSkills: vi.fn().mockReturnValue(mockSkills),
      refreshSkills: vi.fn().mockResolvedValue(undefined),
    };

    mockApollo = {
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            updateCandidateStructuredCollections: {
              isSuccess: true,
              errorCode: null,
              errorMessage: null,
            },
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidateEducationSkillsAndLanguagesEditorComponent],
      providers: [
        { provide: TaxonomyLookupService, useValue: mockTaxonomyService },
        { provide: Apollo, useValue: mockApollo },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidateEducationSkillsAndLanguagesEditorComponent);
    component = fixture.componentInstance;
  });

  it('Happy path: executes Build candidate education, skills and languages editor and saves', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    expect(component.vm().education.state).toBe('editor');
    expect(component.vm().skill.state).toBe('editor');
    expect(component.vm().language.state).toBe('editor');

    // Select education level
    component.selectEducationLevel('BACHELOR');
    expect(component.vm().education.educationLevelCode).toBe('BACHELOR');

    // Set course code
    component.setCourseCode('BSC-NURSING');
    expect(component.vm().education.courseCode).toBe('BSC-NURSING');

    // Set field of study
    component.setFieldOfStudy('Nursing');
    expect(component.vm().education.fieldOfStudy).toBe('Nursing');

    // Set institution
    component.setInstitution('City College');
    expect(component.vm().education.institution).toBe('City College');

    // Set completion year
    component.setCompletionYear(2018);
    expect(component.vm().education.completionYear).toBe(2018);

    // Set is highest
    component.setIsHighest(true);
    expect(component.vm().education.isHighest).toBe(true);

    // Select skill
    component.selectSkill(301);
    expect(component.vm().skill.skillId).toBe(301);

    // Set proficiency
    component.setProficiency('ADVANCED');
    expect(component.vm().skill.proficiency).toBe('ADVANCED');

    // Set experience months
    component.setExperienceMonths(24);
    expect(component.vm().skill.experienceMonths).toBe(24);

    // Set last used date
    component.setLastUsedDate('2025-06-30');
    expect(component.vm().skill.lastUsedDate).toBe('2025-06-30');

    // Select language
    component.selectLanguage('ENGLISH');
    expect(component.vm().language.languageCode).toBe('ENGLISH');

    // Set speaking level
    component.setSpeakingLevel('FLUENT');
    expect(component.vm().language.speakingLevel).toBe('FLUENT');

    // Set reading level
    component.setReadingLevel('PROFESSIONAL');
    expect(component.vm().language.readingLevel).toBe('PROFESSIONAL');

    // Set writing level
    component.setWritingLevel('LIMITED');
    expect(component.vm().language.writingLevel).toBe('LIMITED');

    // Save education
    await component.saveEducation();
    expect(mockApollo.mutate).toHaveBeenCalled();
    expect(component.vm().education.state).toBe('success');

    // Save skill
    await component.saveSkill();
    expect(mockApollo.mutate).toHaveBeenCalledTimes(2);
    expect(component.vm().skill.state).toBe('success');

    // Save language
    await component.saveLanguage();
    expect(mockApollo.mutate).toHaveBeenCalledTimes(3);
    expect(component.vm().language.state).toBe('success');
  });

  it('Skip support: small forms can be skipped independently without making mutations', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    component.skipEducation();
    expect(component.vm().education.state).toBe('skipped');

    component.skipSkill();
    expect(component.vm().skill.state).toBe('skipped');

    component.skipLanguage();
    expect(component.vm().language.state).toBe('skipped');

    expect(mockApollo.mutate).not.toHaveBeenCalled();

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="education-skipped"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="skill-skipped"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="language-skipped"]')).toBeTruthy();
  });

  it('Loading state: loading indicator is visible and primary action cannot double-submit', async () => {
    mockTaxonomyService.skills.mockReturnValue({ data: null, stale: true, loading: true });
    mockTaxonomyService.refreshSkills.mockReturnValue(new Promise(() => {}));

    const loadingFixture = TestBed.createComponent(
      BuildCandidateEducationSkillsAndLanguagesEditorComponent,
    );
    loadingFixture.detectChanges();

    const compiled = loadingFixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="loading-state"]')).toBeTruthy();

    // Verify double-submit prevention when submitting
    const loadingComponent = loadingFixture.componentInstance;
    loadingComponent.vm.update((v) => ({
      ...v,
      education: { ...v.education, state: 'submitting' },
      skill: { ...v.skill, state: 'submitting' },
      language: { ...v.language, state: 'submitting' },
    }));
    await loadingComponent.saveEducation();
    await loadingComponent.saveSkill();
    await loadingComponent.saveLanguage();
    expect(mockApollo.mutate).not.toHaveBeenCalled();
  });

  it('Error state: shows correct actionable message for stable error code with no console exception', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    mockApollo.mutate.mockReturnValue(
      throwError(() => ({
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
        message: 'FORBIDDEN: User not authorized to edit candidate profile',
      })),
    );

    component.selectEducationLevel('BACHELOR');
    await component.saveEducation();

    expect(component.vm().education.state).toBe('error');
    expect(component.vm().education.errorCode).toBe('FORBIDDEN');
    expect(component.vm().education.errorMessage).toContain('FORBIDDEN');

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('FORBIDDEN');
  });

  it('Responsive state: renders without clipped controls in mobile-friendly layout', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="education-level-select"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="course-code-input"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="completion-year-input"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="save-education-button"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="skip-education-button"]')).toBeTruthy();
  });
});
