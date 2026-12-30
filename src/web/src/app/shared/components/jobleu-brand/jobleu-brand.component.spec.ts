import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { JobleuBrandComponent } from './jobleu-brand.component';

describe('JobleuBrandComponent', () => {
  it('reuses the decorative mark asset without adding page-wide SVG identifiers', () => {
    TestBed.configureTestingModule({ imports: [JobleuBrandComponent] });

    const marks = [1, 2].map(() => {
      const fixture = TestBed.createComponent(JobleuBrandComponent);
      fixture.detectChanges();
      return fixture.nativeElement.querySelector('.jobleu-brand__mark') as HTMLElement;
    });

    for (const mark of marks) {
      const image = mark.querySelector('img');
      expect(image?.getAttribute('src')).toBe('/assets/brand/jobleu-mark.svg');
      expect(image?.getAttribute('alt')).toBe('');
      expect(mark.querySelector('[id]')).toBeNull();
    }
  });
});
