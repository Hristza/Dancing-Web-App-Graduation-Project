const { test, before, after } = require('node:test');
const assert = require('node:assert');
const { openDatabase } = require('../src/db');
const { createApp } = require('../src/app');

let server;
let baseUrl;
let db;

before(async () => {
  db = openDatabase(':memory:');
  const app = createApp({ db });
  await new Promise((resolve) => {
    server = app.listen(0, resolve);
  });
  baseUrl = `http://127.0.0.1:${server.address().port}`;
});

after(() => {
  server.close();
  db.close();
});

test('базата данни съдържа всички таблици', () => {
  const tables = db
    .prepare("SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'")
    .all()
    .map((t) => t.name);
  for (const t of ['users', 'dance_styles', 'instructors', 'instructor_styles', 'halls',
    'classes', 'class_sessions', 'bookings', 'membership_plans', 'memberships', 'reviews']) {
    assert.ok(tables.includes(t), `липсва таблица ${t}`);
  }
});

test('ограниченията на базата данни се спазват', () => {
  assert.throws(() => db.prepare('INSERT INTO reviews (user_id, class_id, rating) VALUES (5, 2, 6)').run());
  assert.throws(() => db.prepare('INSERT INTO bookings (user_id, session_id) VALUES (5, 1)').run(),
    /UNIQUE/, 'двойно записване за едно и също занимание');
  assert.throws(() => db.prepare('INSERT INTO classes (title, style_id, instructor_id) VALUES (?, 999, 1)').run('X'),
    /FOREIGN KEY/);
});

for (const [path, text] of [
  ['/', 'Танцувай с DanceHub'],
  ['/styles', 'Салса'],
  ['/classes', 'Салса за начинаещи'],
  ['/classes?style=3', 'Хип-хоп Kids'],
  ['/instructors', 'Мария Петрова'],
  ['/schedule', 'Зала „Огледална“'],
]) {
  test(`GET ${path} връща 200 и очаквано съдържание`, async () => {
    const res = await fetch(baseUrl + path);
    assert.strictEqual(res.status, 200);
    assert.ok((await res.text()).includes(text));
  });
}

test('филтърът по стил скрива другите курсове', async () => {
  const html = await (await fetch(`${baseUrl}/classes?style=3`)).text();
  assert.ok(!html.includes('Класически балет'));
});

test('непознат адрес връща 404', async () => {
  const res = await fetch(`${baseUrl}/no-such-page`);
  assert.strictEqual(res.status, 404);
});
