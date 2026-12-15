import { Component, Input, CUSTOM_ELEMENTS_SCHEMA } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatBadgeModule } from '@angular/material/badge';
import { MatIconModule } from '@angular/material/icon';

export interface MobileJobCardData {
  title: string;
  organisationName: string;
  location?: string;
  distance?: number;
  pay?: string;
  workType?: string;
  postedFreshness?: string;
  verified?: boolean;
  keyMatch?: boolean;
}

@Component({
  selector: 'app-mobile-job-card',
  standalone: true,
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  imports: [CommonModule, MatCardModule, MatBadgeModule, MatIconModule],
  templateUrl: './build-mobile-job-card-component.component.html',
})
export class BuildMobileJobCardComponent {
  @Input() job!: MobileJobCardData;
}
