# 4. База данни

## 4.1. Избор на СУБД

За разработката се използва **SQLite 3**, защото базата е един файл и проектът се стартира без инсталиране на сървър. Схемата (`database/schema.sql`) е написана със стандартен SQL и може да бъде пренесена към MySQL или PostgreSQL с минимални промени.

## 4.2. ER диаграма

```mermaid
erDiagram
    USERS ||--o| INSTRUCTORS : "е"
    USERS ||--o{ BOOKINGS : "прави"
    USERS ||--o{ MEMBERSHIPS : "притежава"
    USERS ||--o{ REVIEWS : "пише"
    INSTRUCTORS ||--o{ INSTRUCTOR_STYLES : ""
    DANCE_STYLES ||--o{ INSTRUCTOR_STYLES : ""
    DANCE_STYLES ||--o{ CLASSES : "категоризира"
    INSTRUCTORS ||--o{ CLASSES : "води"
    CLASSES ||--o{ CLASS_SESSIONS : "има"
    HALLS ||--o{ CLASS_SESSIONS : "се провежда в"
    CLASS_SESSIONS ||--o{ BOOKINGS : "съдържа"
    MEMBERSHIP_PLANS ||--o{ MEMBERSHIPS : "вид"
    CLASSES ||--o{ REVIEWS : "получава"

    USERS {
        int id PK
        text first_name
        text last_name
        text email UK
        text password_hash
        text phone
        text role "student | instructor | admin"
        text created_at
    }
    DANCE_STYLES {
        int id PK
        text name UK
        text description
        text image_url
    }
    INSTRUCTORS {
        int id PK
        int user_id FK
        text bio
        text photo_url
        int experience_years
    }
    INSTRUCTOR_STYLES {
        int instructor_id PK,FK
        int style_id PK,FK
    }
    HALLS {
        int id PK
        text name UK
        int capacity
    }
    CLASSES {
        int id PK
        text title
        text description
        int style_id FK
        int instructor_id FK
        text level
        int max_participants
        real price_per_visit
        int is_active
    }
    CLASS_SESSIONS {
        int id PK
        int class_id FK
        int hall_id FK
        text starts_at
        text ends_at
        text status
    }
    BOOKINGS {
        int id PK
        int user_id FK
        int session_id FK
        text status
        text created_at
    }
    MEMBERSHIP_PLANS {
        int id PK
        text name UK
        int visits
        int validity_days
        real price
    }
    MEMBERSHIPS {
        int id PK
        int user_id FK
        int plan_id FK
        text start_date
        text end_date
        int visits_left
    }
    REVIEWS {
        int id PK
        int user_id FK
        int class_id FK
        int rating
        text comment
        text created_at
    }
```

## 4.3. Описание на таблиците

| Таблица | Предназначение | Важни ограничения |
|---------|---------------|-------------------|
| `users` | Всички потребители | `email` UNIQUE; `role` ∈ {student, instructor, admin} |
| `dance_styles` | Танцови стилове | `name` UNIQUE |
| `instructors` | Допълнителен профил на инструктор (1:1 с `users`) | `user_id` UNIQUE, ON DELETE CASCADE |
| `instructor_styles` | M:N връзка инструктор–стил | Съставен първичен ключ |
| `halls` | Зали | `capacity > 0` |
| `classes` | Курс/група с постоянен инструктор и стил | `level` ∈ {beginner, intermediate, advanced}; `max_participants > 0` |
| `class_sessions` | Конкретно занимание (дата, час, зала) | `ends_at > starts_at` |
| `bookings` | Записване на курсист за занимание | UNIQUE(`user_id`, `session_id`) – не може двойно записване |
| `membership_plans` | Видове карти | `visits` NULL = неограничена |
| `memberships` | Закупени карти | брой оставащи посещения, период на валидност |
| `reviews` | Отзиви | `rating` между 1 и 5; един отзив на курс от потребител |

## 4.4. Нормализация

Схемата е в **трета нормална форма (3НФ)**:

- всички атрибути са атомарни (1НФ);
- няма частични зависимости от съставни ключове – единствената таблица със съставен ключ (`instructor_styles`) няма неключови атрибути (2НФ);
- няма транзитивни зависимости – например името на стила се пази само в `dance_styles`, а `classes` съдържа само `style_id` (3НФ).

Връзката много-към-много между инструктори и стилове е разбита чрез свързващата таблица `instructor_styles`.

## 4.5. Цялост на данните

- **Външни ключове** с `ON DELETE CASCADE` там, където зависимите записи нямат смисъл без родителя (напр. записванията при изтриване на занимание).
- **CHECK ограничения** за изброими стойности и положителни числа.
- **Индекси** върху `class_sessions.starts_at`, `bookings.session_id` и `classes.style_id` за бързо зареждане на разписанието.

## 4.6. Инициализация

```bash
npm run db:init    # създава базата с тестови данни, ако не съществува
npm run db:reset   # изтрива и създава базата наново
```

Тестовите данни са в `database/seed.sql`: 6 потребители, 5 стила, 3 инструктора, 2 зали, 5 курса, 6 занимания, 3 вида карти, записвания и отзиви.
