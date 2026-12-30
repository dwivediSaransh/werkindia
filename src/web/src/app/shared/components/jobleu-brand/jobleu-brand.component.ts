import { Component, input } from '@angular/core';

@Component({
  selector: 'iw-jobleu-brand',
  standalone: true,
  template: `
    <span
      class="jobleu-brand"
      [class.jobleu-brand--sm]="size() === 'sm'"
      [class.jobleu-brand--lg]="size() === 'lg'"
    >
      <span class="jobleu-brand__mark" aria-hidden="true">
        <img src="/assets/brand/jobleu-mark.svg" alt="" width="64" height="64" />
      </span>
      @if (showWordmark()) {
        <span class="jobleu-brand__text">
          <strong class="jobleu-brand__name"
            >Jobleu<span class="jobleu-brand__tld">.com</span></strong
          >
          @if (subtitle()) {
            <small class="jobleu-brand__subtitle">{{ subtitle() }}</small>
          }
        </span>
      }
    </span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
    }

    .jobleu-brand {
      display: inline-flex;
      align-items: center;
      gap: 0.7rem;
      line-height: 1.1;
    }

    .jobleu-brand__mark {
      display: inline-flex;
      width: 40px;
      height: 40px;
      flex-shrink: 0;
      border-radius: 11px;
      box-shadow: 0 4px 12px rgba(15, 118, 110, 0.22);
    }

    .jobleu-brand__mark img {
      width: 100%;
      height: 100%;
      display: block;
    }

    .jobleu-brand--sm .jobleu-brand__mark {
      width: 34px;
      height: 34px;
      border-radius: 9px;
    }

    .jobleu-brand--lg .jobleu-brand__mark {
      width: 56px;
      height: 56px;
      border-radius: 15px;
    }

    .jobleu-brand__text {
      display: flex;
      flex-direction: column;
      text-align: left;
    }

    .jobleu-brand__name {
      display: block;
      font-size: 1.2rem;
      font-weight: 800;
      letter-spacing: -0.03em;
      color: var(--iw-ink, #15343b);
    }

    .jobleu-brand--sm .jobleu-brand__name {
      font-size: 1.08rem;
    }

    .jobleu-brand--lg .jobleu-brand__name {
      font-size: 1.5rem;
    }

    .jobleu-brand__tld {
      font-size: 0.72em;
      font-weight: 700;
      color: var(--iw-brand, #0f766e);
    }

    .jobleu-brand__subtitle {
      display: block;
      margin-top: 0.18rem;
      font-size: 0.75rem;
      font-weight: 500;
      color: var(--iw-muted, #526575);
    }
  `,
})
export class JobleuBrandComponent {
  readonly subtitle = input<string>('');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly showWordmark = input<boolean>(true);
}
