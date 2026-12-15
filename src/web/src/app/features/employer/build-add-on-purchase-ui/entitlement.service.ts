import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class EntitlementService {
  async getEntitlements(orgId: string | null): Promise<any> {
    // Placeholder implementation
    return { unlocks: 5, reveals: 3 };
  }
}
