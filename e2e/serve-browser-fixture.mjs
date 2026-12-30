import http from "node:http";
import { pathToFileURL } from "node:url";
import { resolve } from "node:path";

const entry = resolve(
  process.env.INDIAWORKS_E2E_WEB_ENTRY ??
    "../src/web/dist/indiaworks-web/server/server.mjs",
);
const { reqHandler } = await import(pathToFileURL(entry).href);

http
  .createServer((request, response) => {
    if (
      request.url?.startsWith("/api/") ||
      request.url?.startsWith("/graphql")
    ) {
      response.writeHead(503).end();
      return;
    }
    reqHandler(request, response, () => {
      if (!response.headersSent) response.writeHead(404).end();
    });
  })
  .listen(Number(process.env.INDIAWORKS_E2E_PORT ?? "18473"), "127.0.0.1");
