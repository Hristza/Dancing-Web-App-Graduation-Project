const fs = require('fs');
const path = require('path');
const Database = require('better-sqlite3');
const config = require('../config');

/**
 * Отваря връзка към SQLite базата данни.
 * Ако базата е празна (няма таблици), автоматично прилага схемата и тестовите данни.
 */
function openDatabase(dbPath = config.dbPath) {
  if (dbPath !== ':memory:') {
    fs.mkdirSync(path.dirname(dbPath), { recursive: true });
  }
  const db = new Database(dbPath);
  db.pragma('foreign_keys = ON');

  const hasTables = db
    .prepare("SELECT COUNT(*) AS n FROM sqlite_master WHERE type = 'table' AND name = 'users'")
    .get().n > 0;

  if (!hasTables) {
    db.exec(fs.readFileSync(config.schemaPath, 'utf8'));
    db.exec(fs.readFileSync(config.seedPath, 'utf8'));
  }
  return db;
}

module.exports = { openDatabase };
