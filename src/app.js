const path = require('path');
const express = require('express');
const { openDatabase } = require('./db');

/**
 * Създава и конфигурира Express приложението.
 * Базата данни се подава отвън, за да може тестовете да използват база в паметта.
 */
function createApp({ db = openDatabase() } = {}) {
  const app = express();

  app.set('view engine', 'ejs');
  app.set('views', path.join(__dirname, 'views'));
  app.locals.db = db;

  app.use(express.urlencoded({ extended: false }));
  app.use(express.json());
  app.use(express.static(path.join(__dirname, '..', 'public')));

  // Текущият път – използва се за маркиране на активния линк в менюто
  app.use((req, res, next) => {
    res.locals.currentPath = req.path;
    next();
  });

  app.use('/', require('./routes/home'));
  app.use('/styles', require('./routes/styles'));
  app.use('/classes', require('./routes/classes'));
  app.use('/instructors', require('./routes/instructors'));
  app.use('/schedule', require('./routes/schedule'));

  app.use((req, res) => {
    res.status(404).render('404', { title: 'Страницата не е намерена' });
  });

  // eslint-disable-next-line no-unused-vars
  app.use((err, req, res, next) => {
    console.error(err);
    res.status(500).render('error', { title: 'Грешка', message: 'Възникна неочаквана грешка.' });
  });

  return app;
}

module.exports = { createApp };
