import { gql } from 'apollo-angular';

/**
 * GraphQL operations for Build Invoice/History Section on Employer Billing Page (IW8-239 / BILL-012).
 * Consumes IW8-238 getInvoices query.
 */
export const GET_INVOICES_QUERY = gql`
  query GetInvoices($organisationId: ID!) {
    getInvoices(organisationId: $organisationId) {
      id
      totalAmount
      currency
      status
      transactionCount
      startDate
      endDate
    }
  }
`;

export interface InvoiceItem {
  id: number;
  totalAmount: number;
  currency: string;
  status: string;
  transactionCount: number;
  startDate: string | null;
  endDate: string | null;
}

export interface GetInvoicesQueryResponse {
  getInvoices: InvoiceItem[];
}
