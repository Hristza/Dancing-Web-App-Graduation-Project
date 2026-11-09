const express = require('express');

const router = express.Router();

router.get('/', (req, res) => {
  const sessions = req.app.locals.db
    .prepare(
      `SELECT cs.id, cs.starts_at, cs.ends_at, cs.status,
              c.title, c.max_participants,
              h.name AS hall_name,
              (SELECT COUNT(*) FROM bookings b
                WHERE b.session_id = cs.id AND b.status = 'booked') AS booked
         FROM class_sessions cs
         JOIN classes c ON c.id = cs.class_id
         JOIN halls h   ON h.id = cs.hall_id
        WHERE cs.status = 'scheduled'
        ORDER BY cs.starts_at`
    )
    .all();
  res.render('schedule', { title: 'Разписание', sessions });
});

module.exports = router;
