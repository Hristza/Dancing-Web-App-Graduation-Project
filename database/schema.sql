-- =============================================================
-- DanceHub – схема на базата данни (начална версия v0.1)
-- СУБД: SQLite 3 (лесно преносима към MySQL / PostgreSQL)
-- =============================================================

PRAGMA foreign_keys = ON;

-- Потребители на системата (курсисти, инструктори, администратори)
CREATE TABLE IF NOT EXISTS users (
    id             INTEGER PRIMARY KEY AUTOINCREMENT,
    first_name     TEXT    NOT NULL,
    last_name      TEXT    NOT NULL,
    email          TEXT    NOT NULL UNIQUE,
    password_hash  TEXT    NOT NULL,
    phone          TEXT,
    role           TEXT    NOT NULL DEFAULT 'student'
                   CHECK (role IN ('student', 'instructor', 'admin')),
    created_at     TEXT    NOT NULL DEFAULT (datetime('now'))
);

-- Танцови стилове (салса, хип-хоп, латино, балет ...)
CREATE TABLE IF NOT EXISTS dance_styles (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    name         TEXT NOT NULL UNIQUE,
    description  TEXT,
    image_url    TEXT
);

-- Профил на инструктор (разширява users с роля 'instructor')
CREATE TABLE IF NOT EXISTS instructors (
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id           INTEGER NOT NULL UNIQUE,
    bio               TEXT,
    photo_url         TEXT,
    experience_years  INTEGER NOT NULL DEFAULT 0 CHECK (experience_years >= 0),
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

-- Връзка много-към-много: кои стилове преподава даден инструктор
CREATE TABLE IF NOT EXISTS instructor_styles (
    instructor_id  INTEGER NOT NULL,
    style_id       INTEGER NOT NULL,
    PRIMARY KEY (instructor_id, style_id),
    FOREIGN KEY (instructor_id) REFERENCES instructors(id)  ON DELETE CASCADE,
    FOREIGN KEY (style_id)      REFERENCES dance_styles(id) ON DELETE CASCADE
);

-- Зали в студиото
CREATE TABLE IF NOT EXISTS halls (
    id        INTEGER PRIMARY KEY AUTOINCREMENT,
    name      TEXT    NOT NULL UNIQUE,
    capacity  INTEGER NOT NULL CHECK (capacity > 0)
);

-- Курсове / групи (напр. "Салса за начинаещи – вторник и четвъртък")
CREATE TABLE IF NOT EXISTS classes (
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    title             TEXT    NOT NULL,
    description       TEXT,
    style_id          INTEGER NOT NULL,
    instructor_id     INTEGER NOT NULL,
    level             TEXT    NOT NULL DEFAULT 'beginner'
                      CHECK (level IN ('beginner', 'intermediate', 'advanced')),
    max_participants  INTEGER NOT NULL DEFAULT 20 CHECK (max_participants > 0),
    price_per_visit   REAL    NOT NULL DEFAULT 0 CHECK (price_per_visit >= 0),
    is_active         INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    FOREIGN KEY (style_id)      REFERENCES dance_styles(id),
    FOREIGN KEY (instructor_id) REFERENCES instructors(id)
);

-- Конкретни занимания (дата и час) от даден курс
CREATE TABLE IF NOT EXISTS class_sessions (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    class_id   INTEGER NOT NULL,
    hall_id    INTEGER NOT NULL,
    starts_at  TEXT    NOT NULL,
    ends_at    TEXT    NOT NULL,
    status     TEXT    NOT NULL DEFAULT 'scheduled'
               CHECK (status IN ('scheduled', 'cancelled', 'completed')),
    CHECK (ends_at > starts_at),
    FOREIGN KEY (class_id) REFERENCES classes(id) ON DELETE CASCADE,
    FOREIGN KEY (hall_id)  REFERENCES halls(id)
);

-- Записвания на курсисти за конкретно занимание
CREATE TABLE IF NOT EXISTS bookings (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id     INTEGER NOT NULL,
    session_id  INTEGER NOT NULL,
    status      TEXT    NOT NULL DEFAULT 'booked'
                CHECK (status IN ('booked', 'cancelled', 'attended', 'no_show')),
    created_at  TEXT    NOT NULL DEFAULT (datetime('now')),
    UNIQUE (user_id, session_id),
    FOREIGN KEY (user_id)    REFERENCES users(id)          ON DELETE CASCADE,
    FOREIGN KEY (session_id) REFERENCES class_sessions(id) ON DELETE CASCADE
);

-- Видове карти / абонаменти, предлагани от студиото
CREATE TABLE IF NOT EXISTS membership_plans (
    id             INTEGER PRIMARY KEY AUTOINCREMENT,
    name           TEXT    NOT NULL UNIQUE,
    visits         INTEGER,            -- NULL = неограничен брой посещения
    validity_days  INTEGER NOT NULL CHECK (validity_days > 0),
    price          REAL    NOT NULL CHECK (price >= 0)
);

-- Закупени карти от курсисти
CREATE TABLE IF NOT EXISTS memberships (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id      INTEGER NOT NULL,
    plan_id      INTEGER NOT NULL,
    start_date   TEXT    NOT NULL,
    end_date     TEXT    NOT NULL,
    visits_left  INTEGER,
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    FOREIGN KEY (plan_id) REFERENCES membership_plans(id)
);

-- Отзиви на курсисти за курсове
CREATE TABLE IF NOT EXISTS reviews (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    user_id     INTEGER NOT NULL,
    class_id    INTEGER NOT NULL,
    rating      INTEGER NOT NULL CHECK (rating BETWEEN 1 AND 5),
    comment     TEXT,
    created_at  TEXT    NOT NULL DEFAULT (datetime('now')),
    UNIQUE (user_id, class_id),
    FOREIGN KEY (user_id)  REFERENCES users(id)   ON DELETE CASCADE,
    FOREIGN KEY (class_id) REFERENCES classes(id) ON DELETE CASCADE
);

-- Индекси за често използвани заявки
CREATE INDEX IF NOT EXISTS idx_sessions_starts_at ON class_sessions(starts_at);
CREATE INDEX IF NOT EXISTS idx_bookings_session   ON bookings(session_id);
CREATE INDEX IF NOT EXISTS idx_classes_style      ON classes(style_id);
