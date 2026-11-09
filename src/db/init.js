/**
 * Скрипт за инициализация на базата данни.
 *   npm run db:init   – създава базата, ако не съществува
 *   npm run db:reset  – изтрива базата и я създава наново с тестови данни
 */
const fs = require('fs');
const config = require('../config');
const { openDatabase } = require('./index');

if (process.argv.includes('--reset') && fs.existsSync(config.dbPath)) {
  fs.unlinkSync(config.dbPath);
  console.log('Старата база данни е изтрита.');
}

const db = openDatabase();
const tables = db
  .prepare("SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name")
  .all()
  .map((t) => t.name);

console.log(`База данни: ${config.dbPath}`);
console.log(`Таблици (${tables.length}): ${tables.join(', ')}`);
db.close();
