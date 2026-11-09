const path = require('path');
require('dotenv').config({ quiet: true });

const ROOT = path.resolve(__dirname, '..');

module.exports = {
  port: Number(process.env.PORT) || 3000,
  dbPath: path.resolve(ROOT, process.env.DB_PATH || 'data/dancehub.sqlite'),
  schemaPath: path.join(ROOT, 'database', 'schema.sql'),
  seedPath: path.join(ROOT, 'database', 'seed.sql'),
  sessionSecret: process.env.SESSION_SECRET || 'dev-secret',
};
