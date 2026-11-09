const express = require('express');

const router = express.Router();

const LEVELS = { beginner: 'Начинаещи', intermediate: 'Средно ниво', advanced: 'Напреднали' };

router.get('/', (req, res) => {
  const styleId = Number(req.query.style) || null;
  const db = req.app.locals.db;
  const classes = db
    .prepare(
      `SELECT c.id, c.title, c.description, c.level, c.max_participants, c.price_per_visit,
              s.name AS style_name,
              u.first_name || ' ' || u.last_name AS instructor_name
         FROM classes c
         JOIN dance_styles s ON s.id = c.style_id
         JOIN instructors i  ON i.id = c.instructor_id
         JOIN users u        ON u.id = i.user_id
        WHERE c.is_active = 1 AND (@styleId IS NULL OR c.style_id = @styleId)
        ORDER BY s.name, c.title`
    )
    .all({ styleId });
  const styles = db.prepare('SELECT id, name FROM dance_styles ORDER BY name').all();
  res.render('classes', { title: 'Курсове', classes, styles, styleId, LEVELS });
});

module.exports = router;
