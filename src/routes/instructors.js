const express = require('express');

const router = express.Router();

router.get('/', (req, res) => {
  const instructors = req.app.locals.db
    .prepare(
      `SELECT i.id, i.bio, i.experience_years,
              u.first_name || ' ' || u.last_name AS name,
              GROUP_CONCAT(s.name, ', ') AS styles
         FROM instructors i
         JOIN users u ON u.id = i.user_id
         LEFT JOIN instructor_styles ist ON ist.instructor_id = i.id
         LEFT JOIN dance_styles s        ON s.id = ist.style_id
        GROUP BY i.id
        ORDER BY name`
    )
    .all();
  res.render('instructors', { title: 'Инструктори', instructors });
});

module.exports = router;
