cd src/web
npm run lint
if [ $? -ne 0 ]; then exit 1; fi
npm test -- --watch=false
if [ $? -ne 0 ]; then exit 1; fi
npm run build
if [ $? -ne 0 ]; then exit 1; fi
