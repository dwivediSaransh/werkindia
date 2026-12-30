import { Component } from '@angular/core';
import { JobleuBrandComponent } from '../../components/jobleu-brand/jobleu-brand.component';

@Component({
  selector: 'iw-not-found',
  standalone: true,
  imports: [JobleuBrandComponent],
  templateUrl: './not-found.component.html',
  styleUrl: './not-found.component.scss',
})
export class NotFoundComponent {}
