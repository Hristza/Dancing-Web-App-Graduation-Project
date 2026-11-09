-- =============================================================
-- DanceHub – тестови (демонстрационни) данни
-- Паролите са временни placeholder стойности; реално хеширане
-- (bcrypt) ще бъде добавено с модула за регистрация/вход.
-- =============================================================

INSERT INTO users (first_name, last_name, email, password_hash, phone, role) VALUES
 ('Админ',   'Студио',    'admin@dancehub.bg',  'TO_BE_HASHED', '0888000000', 'admin'),
 ('Мария',   'Петрова',   'maria@dancehub.bg',  'TO_BE_HASHED', '0888111111', 'instructor'),
 ('Георги',  'Иванов',    'georgi@dancehub.bg', 'TO_BE_HASHED', '0888222222', 'instructor'),
 ('Елена',   'Димитрова', 'elena@dancehub.bg',  'TO_BE_HASHED', '0888333333', 'instructor'),
 ('Иван',    'Стоянов',   'ivan@example.com',   'TO_BE_HASHED', '0888444444', 'student'),
 ('Николета','Колева',    'nikoleta@example.com','TO_BE_HASHED','0888555555', 'student');

INSERT INTO dance_styles (name, description) VALUES
 ('Салса',     'Енергичен латино танц по двойки с кубински произход.'),
 ('Бачата',    'Чувствен танц от Доминиканската република.'),
 ('Хип-хоп',   'Уличен стил с акцент върху ритъм, свобода и импровизация.'),
 ('Балет',     'Класически танц – основа за техника, стойка и гъвкавост.'),
 ('Народни танци', 'Български хора и ръченици за всички възрасти.');

INSERT INTO instructors (user_id, bio, experience_years) VALUES
 (2, 'Състезател по латино танци с над 10 години опит на сцена.', 10),
 (3, 'Хореограф и участник в международни хип-хоп battle-и.', 7),
 (4, 'Възпитаничка на Държавното хореографско училище.', 12);

INSERT INTO instructor_styles (instructor_id, style_id) VALUES
 (1, 1), (1, 2), (2, 3), (3, 4), (3, 5);

INSERT INTO halls (name, capacity) VALUES
 ('Зала „Огледална“', 25),
 ('Зала „Малка“',     12);

INSERT INTO classes (title, description, style_id, instructor_id, level, max_participants, price_per_visit) VALUES
 ('Салса за начинаещи',  'Основни стъпки, водене и следване.',           1, 1, 'beginner',     20, 15),
 ('Бачата – средно ниво','Комбинации, завъртания и музикалност.',          2, 1, 'intermediate', 16, 18),
 ('Хип-хоп Kids',        'Хип-хоп за деца от 8 до 14 години.',             3, 2, 'beginner',     15, 12),
 ('Класически балет',    'Работа на станка, позиции и основни движения.',  4, 3, 'beginner',     12, 20),
 ('Народни танци',       'Хора от всички фолклорни области.',              5, 3, 'intermediate', 25, 10);

INSERT INTO class_sessions (class_id, hall_id, starts_at, ends_at) VALUES
 (1, 1, '2026-11-17 19:00', '2026-11-17 20:00'),
 (1, 1, '2026-11-19 19:00', '2026-11-19 20:00'),
 (2, 1, '2026-11-17 20:15', '2026-11-17 21:30'),
 (3, 2, '2026-11-18 17:00', '2026-11-18 18:00'),
 (4, 2, '2026-11-18 18:30', '2026-11-18 19:45'),
 (5, 1, '2026-11-20 18:00', '2026-11-20 19:30');

INSERT INTO membership_plans (name, visits, validity_days, price) VALUES
 ('Карта 8 посещения',  8,    30, 100),
 ('Карта 12 посещения', 12,   30, 140),
 ('Неограничена карта', NULL, 30, 180);

INSERT INTO memberships (user_id, plan_id, start_date, end_date, visits_left) VALUES
 (5, 1, '2026-11-01', '2026-11-30', 6),
 (6, 3, '2026-11-05', '2026-12-04', NULL);

INSERT INTO bookings (user_id, session_id, status) VALUES
 (5, 1, 'booked'), (5, 3, 'booked'), (6, 4, 'booked'), (6, 6, 'booked');

INSERT INTO reviews (user_id, class_id, rating, comment) VALUES
 (5, 1, 5, 'Страхотна атмосфера и много търпелив инструктор!'),
 (6, 5, 4, 'Много забавно, но залата понякога е пълна.');
