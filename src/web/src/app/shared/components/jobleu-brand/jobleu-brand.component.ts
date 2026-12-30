import { Component, input } from '@angular/core';

let nextGradientId = 0;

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
        <svg viewBox="0 0 64 64" fill="none" xmlns="http://www.w3.org/2000/svg">
          <defs>
            <linearGradient
              [attr.id]="gradientId"
              x1="6"
              y1="4"
              x2="58"
              y2="60"
              gradientUnits="userSpaceOnUse"
            >
              <stop offset="0%" stop-color="#115e59" />
              <stop offset="55%" stop-color="#0f766e" />
              <stop offset="100%" stop-color="#14b8a6" />
            </linearGradient>
          </defs>
          <rect
            x="2"
            y="2"
            width="60"
            height="60"
            rx="16"
            [attr.fill]="'url(#' + gradientId + ')'"
          />
          <path
            d="M39 18v20.5c0 7.2-5.4 12.5-12.6 12.5-5.6 0-10-3.1-11.6-8.1l6.2-2.2c.8 2.4 2.7 3.9 5.3 3.9 3.6 0 5.9-2.4 5.9-6.2V18H39z"
            fill="#ffffff"
          />
          <circle cx="46.5" cy="18.5" r="4.5" fill="#2dd4bf" stroke="#ffffff" stroke-width="2" />
        </svg>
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

    .jobleu-brand__mark svg {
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
  readonly gradientId = `jobleu-grad-${++nextGradientId}`;
}
