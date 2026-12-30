import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  GeographyType,
  TaxonomyLookupService,
} from '../../candidate/create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';

export type DraftUrgency = 'Normal' | 'High' | 'Urgent';

export interface DraftWorkLocation {
  geographyId: string;
  name: string;
  candidateRadiusKm: number | null;
}

const MAX_LOCATIONS = 20;
export const MAX_HIRING_RADIUS_KM = 999_999.99;

export function isValidHiringRadius(radius: number | null): boolean {
  return (
    radius === null ||
    (radius > 0 && radius <= MAX_HIRING_RADIUS_KM && Math.round(radius * 100) / 100 === radius)
  );
}

@Component({
  selector: 'iw-build-vacancy-urgency-and-job-location-wizard-step',
  standalone: true,
  imports: [FormsModule],
  providers: [TaxonomyLookupService],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-vacancy-urgency-and-job-location-wizard-step.component.html',
  styleUrl: './build-vacancy-urgency-and-job-location-wizard-step.component.scss',
})
export class BuildVacancyUrgencyAndJobLocationWizardStepComponent {
  private readonly taxonomy = inject(TaxonomyLookupService);
  readonly vacancyCount = input(1);
  readonly urgency = input<DraftUrgency>('Normal');
  readonly locations = model<DraftWorkLocation[]>([]);
  readonly restoringLocations = input(false);
  readonly restoreError = input(false);
  readonly validationError = input(false);

  readonly vacancyCountChange = output<number>();
  readonly urgencyChange = output<DraftUrgency>();
  readonly retryRestore = output<void>();

  readonly results = this.taxonomy.geographies.asReadonly();
  readonly searched = signal(false);
  readonly maxLocations = MAX_LOCATIONS;
  readonly maxRadius = MAX_HIRING_RADIUS_KM;
  readonly validRadius = isValidHiringRadius;
  searchText = '';
  geographyType: GeographyType = 'LOCALITY';

  resetSearch(): void {
    this.searched.set(false);
  }

  async search(): Promise<void> {
    const term = this.searchText.trim();
    if (term.length < 3 || this.results().loading || this.locations().length >= MAX_LOCATIONS)
      return;
    this.searched.set(true);
    await this.taxonomy.refreshGeographies(this.geographyType, term);
  }

  add(geographyId: string): void {
    const current = this.locations();
    const result = this.results().data?.find((item) => item.id === geographyId);
    if (
      !this.searched() ||
      !result ||
      current.length >= MAX_LOCATIONS ||
      this.hasLocation(geographyId)
    ) {
      return;
    }
    this.locations.set([
      ...current,
      {
        geographyId: result.id,
        name: result.parentName ? result.name + ', ' + result.parentName : result.name,
        candidateRadiusKm: null,
      },
    ]);
  }

  hasLocation(geographyId: string): boolean {
    return this.locations().some((item) => item.geographyId === geographyId);
  }

  makePrimary(geographyId: string): void {
    const current = this.locations();
    const primary = current.find((location) => location.geographyId === geographyId);
    if (primary && current[0] !== primary) {
      this.locations.set([primary, ...current.filter((location) => location !== primary)]);
    }
  }

  remove(geographyId: string): void {
    this.locations.update((current) =>
      current.filter((location) => location.geographyId !== geographyId),
    );
  }

  updateRadius(geographyId: string, candidateRadiusKm: number | null): void {
    this.locations.update((current) =>
      current.map((location) =>
        location.geographyId === geographyId ? { ...location, candidateRadiusKm } : location,
      ),
    );
  }
}
