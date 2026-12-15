import { ApolloClientOptions } from '@apollo/client/core';
import { HttpLink } from 'apollo-angular/http';
import { InMemoryCache } from '@apollo/client/cache';
import { AuthSessionStore } from '../auth/auth-session.store';
import { inject, DestroyRef } from '@angular/core';
import { authLink } from './auth-link';

export function provideIndiaWorksApollo(): ApolloClientOptions {
  const http = inject(HttpLink);
  const cache = new InMemoryCache();
  const remove = inject(AuthSessionStore).onIdentityChange(() => {
    cache.restore({});
  });
  inject(DestroyRef).onDestroy(remove);
  return {
    link: authLink().concat(http.create({ uri: '/graphql' })),
    cache,
  };
}
