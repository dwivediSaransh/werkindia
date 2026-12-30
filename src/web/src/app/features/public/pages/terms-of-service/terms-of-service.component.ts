import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { JobleuBrandComponent } from '../../../../shared/components/jobleu-brand/jobleu-brand.component';

@Component({
  selector: 'iw-terms-of-service',
  standalone: true,
  imports: [RouterLink, JobleuBrandComponent],
  template: `
    <div class="legal-page">
      <header class="legal-bar">
        <a routerLink="/candidate/jobs" class="brand" aria-label="Jobleu home">
          <iw-jobleu-brand size="sm" subtitle="Terms &amp; Trust" />
        </a>
        <nav class="legal-nav" aria-label="Legal navigation">
          <a routerLink="/privacy">Privacy Policy</a>
          <a routerLink="/candidate/otp-login">Candidate Login</a>
          <a routerLink="/employer/otp-login">Employer Login</a>
        </nav>
      </header>

      <main class="legal-content">
        <article class="legal-card">
          <p class="eyebrow">Jobleu.com · Legal</p>
          <h1>Terms of Service</h1>
          <p class="updated">
            Effective date: December 2026 · Applicable to Jobleu.com candidates and employers
          </p>

          <section>
            <h2>1. Acceptance of Terms</h2>
            <p>
              By signing in to or using Jobleu.com as a candidate, employer, or authorised team
              member, you agree to these Terms of Service and our
              <a routerLink="/privacy">Privacy Policy</a>.
            </p>
          </section>

          <section>
            <h2>2. Zero Candidate Fees &amp; Fair Hiring</h2>
            <p>
              Jobleu.com is free for job seekers to browse and apply to published opportunities.
              Employers and recruiters are strictly prohibited from charging candidates application,
              registration, interview, or placement fees. Listings that violate this policy are
              removed and accounts may be suspended.
            </p>
          </section>

          <section>
            <h2>3. Employer Responsibilities &amp; Verification</h2>
            <ul>
              <li>
                Provide accurate company details, pay ranges, work locations, and shift
                requirements.
              </li>
              <li>
                Use unlocked candidate contact information solely for legitimate recruitment for the
                stated role.
              </li>
              <li>Respect candidate privacy, opt-out requests, and do-not-contact flags.</li>
            </ul>
          </section>

          <section>
            <h2>4. Subscriptions, Credits &amp; Billing</h2>
            <p>
              Employer subscriptions, candidate unlock entitlements, and job promotions are governed
              by the plan terms displayed at checkout. All billing events, free quotas, and paid
              unlocks are recorded transparently in your Employer Billing workspace.
            </p>
          </section>

          <section>
            <h2>5. Account Security &amp; Acceptable Use</h2>
            <p>
              You are responsible for safeguarding access to your OTP credentials and authorised
              devices. Automated scraping, impersonation, spam, or misuse of candidate data is
              prohibited.
            </p>
          </section>

          <section>
            <h2>6. Contact</h2>
            <p>
              Questions about these terms can be directed to
              <strong>support&#64;jobleu.com</strong>.
            </p>
          </section>

          <footer class="legal-footer">
            <a class="link-btn" routerLink="/privacy">Read Privacy Policy &rarr;</a>
            <a class="link-btn secondary" routerLink="/candidate/otp-login"
              >Back to Candidate Login</a
            >
            <a class="link-btn secondary" routerLink="/employer/otp-login"
              >Back to Employer Login</a
            >
          </footer>
        </article>
      </main>
    </div>
  `,
  styles: `
    .legal-page {
      min-height: 100vh;
      background: var(--iw-canvas, #f5f7f2);
      color: var(--iw-ink, #15343b);
    }
    .legal-bar {
      position: sticky;
      top: 0;
      z-index: 20;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      flex-wrap: wrap;
      padding: 0.75rem clamp(1rem, 4vw, 3rem);
      background: rgba(255, 255, 255, 0.94);
      backdrop-filter: blur(12px);
      border-bottom: 1px solid var(--iw-border-soft, #dce5e7);
      box-shadow: var(--iw-shadow-sm);
    }
    .brand {
      text-decoration: none;
      color: inherit;
    }
    .legal-nav {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
    }
    .legal-nav a {
      padding: 0.5rem 0.85rem;
      border-radius: var(--iw-radius-sm, 8px);
      color: var(--iw-muted, #526575);
      text-decoration: none;
      font-size: 0.875rem;
      font-weight: 600;
    }
    .legal-nav a:hover {
      background: var(--iw-brand-soft, #e9f5f2);
      color: var(--iw-brand, #0f766e);
    }
    .legal-content {
      max-width: 820px;
      margin: 0 auto;
      padding: clamp(1.5rem, 4vw, 3rem) 1rem 4rem;
    }
    .legal-card {
      background: var(--iw-surface, #ffffff);
      border: 1px solid var(--iw-border-soft, #dce5e7);
      border-radius: var(--iw-radius-lg, 16px);
      box-shadow: var(--iw-shadow-sm);
      padding: clamp(1.5rem, 4vw, 2.75rem);
    }
    .eyebrow {
      display: inline-flex;
      padding: 0.28rem 0.7rem;
      border-radius: 999px;
      background: var(--iw-brand-soft, #e9f5f2);
      border: 1px solid var(--iw-brand-border, #99d5cc);
      color: var(--iw-brand, #0f766e);
      font-size: 0.75rem;
      font-weight: 700;
      letter-spacing: 0.05em;
      text-transform: uppercase;
      margin: 0 0 0.75rem;
    }
    h1 {
      font-size: clamp(1.85rem, 4vw, 2.5rem);
      letter-spacing: -0.03em;
      margin: 0 0 0.4rem;
    }
    .updated {
      color: var(--iw-muted, #526575);
      font-size: 0.875rem;
      margin: 0 0 1.75rem;
      padding-bottom: 1.25rem;
      border-bottom: 1px solid var(--iw-border-soft, #dce5e7);
    }
    section {
      margin-bottom: 1.5rem;
    }
    h2 {
      font-size: 1.125rem;
      margin: 0 0 0.5rem;
      color: var(--iw-ink, #15343b);
    }
    p,
    li {
      color: var(--iw-muted, #526575);
      line-height: 1.7;
      font-size: 0.95rem;
    }
    p a {
      color: var(--iw-brand, #0f766e);
      font-weight: 600;
    }
    ul {
      padding-left: 1.25rem;
      margin: 0.5rem 0;
    }
    .legal-footer {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
      margin-top: 2rem;
      padding-top: 1.5rem;
      border-top: 1px solid var(--iw-border-soft, #dce5e7);
    }
    .link-btn {
      display: inline-flex;
      align-items: center;
      min-height: 44px;
      padding: 0.6rem 1.1rem;
      border-radius: var(--iw-radius-sm, 8px);
      background: var(--iw-brand, #0f766e);
      color: #ffffff;
      text-decoration: none;
      font-size: 0.875rem;
      font-weight: 650;
    }
    .link-btn:hover {
      background: var(--iw-brand-hover, #0d665f);
    }
    .link-btn.secondary {
      background: var(--iw-surface, #ffffff);
      color: var(--iw-ink, #15343b);
      border: 1px solid var(--iw-border, #cbd5df);
    }
    .link-btn.secondary:hover {
      background: var(--iw-brand-soft, #e9f5f2);
      border-color: var(--iw-brand-border, #99d5cc);
      color: var(--iw-brand-dark, #115e59);
    }
  `,
})
export class TermsOfServiceComponent {}
