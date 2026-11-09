const express = require('express');

const router = express.Router();

router.get('/', (req, res) => {
  const { db } = req.app.locals;
  const stats = {
    styles: db.prepare('SELECT COUNT(*) AS n FROM dance_styles').get().n,
    classes: db.prepare('SELECT COUNT(*) AS n FROM classes WHERE is_active = 1').get().n,
    instructors: db.prepare('SELECT COUNT(*) AS n FROM instructors').get().n,
  };
  const styles = db.prepare('SELECT id, name, description FROM dance_styles ORDER BY name').all();
  res.render('index', { title: 'Начало', stats, styles });
});

module.exports = router;
