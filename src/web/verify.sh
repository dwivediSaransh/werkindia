npm run lint
if [ $? -ne 0 ]; then exit 1; fi
npm test -- --watch=false --include src/app/features/employer/build-role-specialisation-work-context-wizard-step/**/*.spec.ts
if [ $? -ne 0 ]; then exit 1; fi
npm run build
if [ $? -ne 0 ]; then exit 1; fi
