export interface JobFeedConnection {
  edges: {
    cursor: string;
    node: {
      id: string;
      title: string;
      organisationName: string;
      // Add other fields as needed
    };
  }[];
  pageInfo: {
    hasNextPage: boolean;
    endCursor: string | null;
  };
}
