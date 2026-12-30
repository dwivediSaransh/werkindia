import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { JobleuBrandComponent } from '../../../../shared/components/jobleu-brand/jobleu-brand.component';

@Component({
  selector: 'iw-admin-dashboard',
  standalone: true,
  imports: [RouterLink, JobleuBrandComponent],
  templateUrl: './admin-dashboard.component.html',
  styleUrl: './admin-dashboard.component.scss',
})
export class AdminDashboardComponent {
  readonly vm = signal<'loading' | 'success'>('loading');

  ngOnInit(): void {
    setTimeout(() => {
      this.vm.set('success');
    }, 500);
  }
}
