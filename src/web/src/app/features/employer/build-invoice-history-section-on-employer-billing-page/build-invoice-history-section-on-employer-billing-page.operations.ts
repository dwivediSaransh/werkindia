import { gql } from 'apollo-angular';

export const GET_BILLING_HISTORY_QUERY = gql`
  query GetBillingHistory($organisationId: UUID!) {
    getInvoices(organisationId: $organisationId) {
      id
      totalAmount
      currency
      status
      startDate
      endDate
    }
    getPaymentTransactions(organisationId: $organisationId) {
      id
      billingInvoiceId
      amount
      currency
      status
      transactionType
      occurredAt
    }
  }
`;

export interface BillingHistory {
  getInvoices: {
    id: number;
    totalAmount: string | number;
    currency: string;
    status: string;
    startDate: string | null;
    endDate: string | null;
  }[];
  getPaymentTransactions: {
    id: number;
    billingInvoiceId: number | null;
    amount: string | number;
    currency: string;
    status: string;
    transactionType: string;
    occurredAt: string;
  }[];
}
