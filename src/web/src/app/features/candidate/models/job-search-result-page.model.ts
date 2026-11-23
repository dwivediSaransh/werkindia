export interface JobSearchResultPage {
  items: any[];
  pageInfo: {
    hasNextPage: boolean;
    endCursor: string | null;
  };
}
