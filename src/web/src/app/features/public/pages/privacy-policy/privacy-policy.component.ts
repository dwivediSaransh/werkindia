import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { JobleuBrandComponent } from '../../../../shared/components/jobleu-brand/jobleu-brand.component';

@Component({
  selector: 'iw-privacy-policy',
  standalone: true,
  imports: [RouterLink, JobleuBrandComponent],
  template: `
    <div class="legal-page">
      <header class="legal-bar">
        <a routerLink="/candidate/jobs" class="brand" aria-label="Jobleu home">
          <iw-jobleu-brand size="sm" subtitle="Privacy &amp; Trust" />
        </a>
        <nav class="legal-nav" aria-label="Legal navigation">
          <a routerLink="/terms">Terms of Service</a>
          <a routerLink="/candidate/otp-login">Candidate Login</a>
          <a routerLink="/employer/otp-login">Employer Login</a>
        </nav>
      </header>

      <main class="legal-content">
        <article class="legal-card">
          <p class="eyebrow">Jobleu.com · Legal</p>
          <h1>Privacy Policy</h1>
          <p class="updated">
            Effective date: December 2026 · Applicable to Jobleu.com web and mobile services
          </p>

          <section>
            <h2>1. Information We Collect</h2>
            <p>
              Jobleu.com collects only the information needed to connect job seekers with verified
              employers: your mobile number or email address for OTP authentication, profile details
              you choose to add (such as work experience, skills, preferred city, and salary
              expectations), and employer organisation verification records.
            </p>
          </section>

          <section>
            <h2>2. Candidate Privacy &amp; Contact Masking</h2>
            <p>
              Candidate phone numbers and email addresses are never exposed in public search results
              or unverified listings. Contact details remain masked until you apply to a role or an
              authenticated, verified employer completes an auditable contact reveal in accordance
              with your discoverability settings.
            </p>
            <p>
              Sensitive government identifiers (such as Aadhaar or PAN numbers) are never displayed
              in search projections, public URLs, or application logs.
            </p>
          </section>

          <section>
            <h2>3. Authentication &amp; Communications</h2>
            <p>
              Mobile and email one-time passcodes (OTPs) are used strictly for account sign-in,
              session security, and abuse prevention. You can manage your job alerts, SMS, WhatsApp,
              and in-app notification preferences at any time from your account settings.
            </p>
          </section>

          <section>
            <h2>4. Your Controls &amp; Rights</h2>
            <ul>
              <li>
                Toggle profile discoverability or hide your profile from talent searches at any
                time.
              </li>
              <li>
                Block specific employers or report suspicious job postings directly inside
                Jobleu.com.
              </li>
              <li>
                Request access, correction, or deletion of your personal data in line with
                applicable Indian data protection law.
              </li>
            </ul>
          </section>

          <section>
            <h2>5. Contact &amp; Grievance Support</h2>
            <p>
              For privacy inquiries, data deletion requests, or trust and safety concerns, contact
              our privacy team at <strong>privacy&#64;jobleu.com</strong>.
            </p>
          </section>

          <footer class="legal-footer">
            <a class="link-btn" routerLink="/terms">Read Terms of Service &rarr;</a>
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
export class PrivacyPolicyComponent {}
