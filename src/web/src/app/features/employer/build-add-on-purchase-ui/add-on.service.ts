import { Injectable } from '@angular/core';
import { Apollo, gql } from 'apollo-angular';

// GraphQL query and mutation definitions
const GET_AVAILABLE_ADD_ONS = gql`
  query GetAvailableAddOns {
    getAvailableAddOns {
      type
      name
      description
    }
  }
`;

const PURCHASE_ADD_ON = gql`
  mutation PurchaseAddOn($input: PurchaseAddOnInputType!) {
    purchaseAddOn(input: $input) {
      isSuccessful
      redirectUrl
      errorCode
      errorMessage
    }
  }
`;

interface AddOnOption {
  type: string;
  name: string;
  description: string;
}

interface PurchaseAddOnResult {
  isSuccessful: boolean;
  redirectUrl?: string;
  errorCode?: string;
  errorMessage?: string;
}

@Injectable({
  providedIn: 'root',
})
export class AddOnService {
  constructor(private apollo: Apollo) {}

  async getAvailableAddOns(orgId: string | null): Promise<AddOnOption[]> {
    const result = await this.apollo
      .query<{ getAvailableAddOns: AddOnOption[] }>({
        query: GET_AVAILABLE_ADD_ONS,
        fetchPolicy: 'network-only',
      })
      .toPromise();

    return (result?.data?.getAvailableAddOns ?? []).map((addOn) => ({
      type: addOn.type,
      name: addOn.name,
      description: addOn.description,
    }));
  }

  async purchaseAddOn(orgId: string, addOnType: string, quantity: number = 1): Promise<string> {
    const variables = {
      input: {
        addOnType,
        quantity,
        organisationId: orgId,
      },
    };

    const result = await this.apollo
      .mutate<{ purchaseAddOn: PurchaseAddOnResult }>({
        mutation: PURCHASE_ADD_ON,
        variables,
      })
      .toPromise();

    const response = result?.data?.purchaseAddOn;
    if (!response) {
      throw new Error('No response returned from purchase add-on mutation.');
    }
    if (!response.isSuccessful) {
      throw new Error(`Purchase failed: ${response.errorCode} - ${response.errorMessage}`);
    }

    if (!response.redirectUrl) {
      throw new Error('No redirect URL returned from purchase add-on mutation.');
    }

    return response.redirectUrl;
  }
}
