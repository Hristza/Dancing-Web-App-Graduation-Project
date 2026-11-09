const express = require('express');

const router = express.Router();

router.get('/', (req, res) => {
  const styles = req.app.locals.db
    .prepare(
      `SELECT s.id, s.name, s.description, COUNT(c.id) AS class_count
         FROM dance_styles s
         LEFT JOIN classes c ON c.style_id = s.id AND c.is_active = 1
        GROUP BY s.id
        ORDER BY s.name`
    )
    .all();
  res.render('styles', { title: 'Танцови стилове', styles });
});

module.exports = router;
