import { createServer } from 'node:http';

if (process.env.PARTIES_OWNERSHIP_OCCUPIED === '1') process.exit(97);
createServer((_request, response) => response.end('managed fixture'))
  .listen(Number(process.env.PARTIES_OWNERSHIP_PORT), '127.0.0.1');
