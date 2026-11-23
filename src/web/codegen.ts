import type { CodegenConfig } from '@graphql-codegen/cli';

const config: CodegenConfig = {
  schema: './schema.graphql',
  generates: {
    './src/app/core/graphql/generated/': {
      preset: 'client',
      config: {
        scalars: {
          UUID: 'string',
          DateTime: 'string',
          Date: 'string',
          LocalDate: 'string',
          Decimal: 'number',
          Long: 'number',
        },
      },
      presetConfig: {
        client: {
          addTypename: false,
        },
        fragmentMasking: false,
        scalars: {
          DateTime: 'string',
        },
      },
      documents: [
        'src/app/features/candidate/configure-apollo-angular-and-typed-graphql-code-generation/*.graphql',
        'src/app/**/*.graphql',
      ],
    },
  },
};

export default config;
