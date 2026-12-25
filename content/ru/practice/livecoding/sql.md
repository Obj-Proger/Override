---
id: practice.livecoding.sql
title: Задачи на SQL
level: junior
tracks: [backend, fullstack]
minutes: 55
order: 6
requires: [practice.livecoding.review, pg.queries.window]
quickCheck: [grain-first, second-max, self-join-manager, dup-delete]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-null
type: output
lang: sql
prompt: Что вернёт запрос?
code: |
  WITH t(x) AS (VALUES (10), (NULL), (20))
  SELECT COUNT(*) - COUNT(x) FROM t;
answer: "1"
explain: |
  `COUNT(*)` считает строки (3), `COUNT(x)` — только не `NULL` значения (2). На собеседовании `NULL` — первая ловушка почти любой SQL-задачи.
```

::::

::::part Как решать SQL-задачу

### Сначала — зерно результата

Перед запросом ответьте: **одна строка результата — это что?** Один клиент? Один клиент за месяц? Один отдел? Это «зерно» определяет `GROUP BY` или `PARTITION BY`. Ошибка в зерне — самая частая: выводят по строке на заказ, когда нужна строка на клиента.

### Уточняющие вопросы

| Вопрос | Почему важно |
|---|---|
| Клиенты без заказов нужны? | `JOIN` или `LEFT JOIN` |
| Что при равных значениях? | `ROW_NUMBER`, `RANK` или `DENSE_RANK` |
| Могут ли быть `NULL`? | `COUNT(col)` и `COUNT(*)`, `NOT IN` с `NULL` |
| Нужны ли пустые периоды? | `generate_series` и `LEFT JOIN` |
| Порядок результата? | `ORDER BY` в конце |

### Строим по шагам через CTE

Сложный запрос пишут слоями: каждый `WITH` — один понятный шаг, который можно проверить отдельно.

```sql
WITH paid AS (                -- 1. только оплаченные заказы
    SELECT customer_id, total FROM orders WHERE status = 'paid'
),
per_customer AS (             -- 2. сумма на клиента
    SELECT customer_id, SUM(total) AS spent FROM paid GROUP BY customer_id
)
SELECT c.name, p.spent        -- 3. имена и сортировка
FROM per_customer p
JOIN customers c ON c.id = p.customer_id
ORDER BY p.spent DESC;
```

Проговаривайте каждый шаг, как в задачах на код: интервьюер видит ход мысли и может поправить раньше.

### Проверка на маленьком примере

Прикиньте результат на 3–4 строках: что даст `JOIN`, сколько строк останется после `GROUP BY`. Так ловятся дубли строк после соединения «один ко многим» — из-за них суммы получаются в разы больше.

```quiz
id: grain-first
type: choice
prompt: "Задача: «для каждого отдела выведите самую высокую зарплату». Какое зерно у результата?"
options:
  - "Одна строка на отдел: GROUP BY department_id"
  - "Одна строка на сотрудника"
  - "Одна строка на всю таблицу"
  - "Одна строка на зарплату"
answer: 0
explain: |
  «Для каждого X» почти всегда задаёт зерно: строка на X.
variants:
  - prompt: "Задача: «выручка каждого магазина по месяцам». Какое зерно у результата?"
    options:
      - "Одна строка на пару (магазин, месяц)"
      - "Одна строка на магазин"
      - "Одна строка на заказ"
      - "Одна строка на месяц"
    explain: |
      Группировка по двум полям: `GROUP BY shop_id, date_trunc('month', created_at)`.
```

```quiz
id: join-dup
type: output
lang: sql
prompt: Что вернёт запрос?
code: |
  WITH orders(id, total) AS (VALUES (1, 100), (2, 50)),
       items(order_id, sku) AS (VALUES (1, 'a'), (1, 'b'), (1, 'c'), (2, 'd'))
  SELECT SUM(o.total)
  FROM orders o
  JOIN items i ON i.order_id = o.id;
answer: "350"
explain: |
  Соединение «один ко многим» размножает строку заказа 1 на три позиции: 100 × 3 + 50 = 350 вместо 150. Суммы считают до соединения или по уникальным заказам.
```

```quiz
id: left-or-inner
type: choice
prompt: "Нужно вывести всех клиентов и число их заказов, включая тех, у кого заказов нет. Какой запрос верный?"
options:
  - "FROM customers c LEFT JOIN orders o ON o.customer_id = c.id … COUNT(o.id)"
  - "FROM customers c JOIN orders o … COUNT(*)"
  - "FROM customers c LEFT JOIN orders o … COUNT(*)"
  - "FROM orders o LEFT JOIN customers c … COUNT(o.id)"
answer: 0
explain: |
  `JOIN` теряет клиентов без заказов. С `LEFT JOIN` и `COUNT(*)` клиент без заказов получит 1, потому что строка с `NULL` тоже считается; `COUNT(o.id)` даст 0.
```

::::

::::part Классика: ранги, дубли, самосоединение

### N-е по величине

«Вторая по величине зарплата» — пожалуй, самая известная задача. Уточните: вторая **различная** (при зарплатах 100, 100, 90 ответ 90) или вторая по порядку? Для различных:

```sql
SELECT salary
FROM (
    SELECT salary, DENSE_RANK() OVER (ORDER BY salary DESC) AS r
    FROM employees
) t
WHERE r = 2
LIMIT 1;
```

`DENSE_RANK` не пропускает номера после равных; `RANK` дал бы 1, 1, 3, а `ROW_NUMBER` — 1, 2, 3 и вернул бы 100. Если второй зарплаты нет, такой запрос вернёт пустой результат; если нужен `NULL` — обернуть: `SELECT (подзапрос) AS second`.

### Самосоединение

Таблица ссылается сама на себя: сотрудник → руководитель (`manager_id`). Чтобы сравнить сотрудника с его руководителем, таблицу соединяют саму с собой под двумя псевдонимами:

```sql
SELECT e.name
FROM employees e
JOIN employees m ON m.id = e.manager_id
WHERE e.salary > m.salary;
```

### Дубликаты

Найти: `GROUP BY` по признаку дубля и `HAVING COUNT(*) > 1`. Удалить, оставив одну запись (например, с наименьшим `id`):

```sql
DELETE FROM users u
USING users keep
WHERE lower(u.email) = lower(keep.email)
  AND u.id > keep.id;
```

Удаляется строка, у которой есть «близнец» с меньшим `id`. Вариант через `ROW_NUMBER() OVER (PARTITION BY lower(email) ORDER BY id)` и удаление строк с номером больше 1 — тоже хороший ответ.

### Первая запись в группе

«Первый заказ каждого клиента» в PostgreSQL удобно решать `DISTINCT ON`:

```sql
SELECT DISTINCT ON (customer_id) customer_id, id, created_at
FROM orders
ORDER BY customer_id, created_at, id;
```

`DISTINCT ON` оставляет первую строку каждой группы по порядку `ORDER BY`, поэтому `ORDER BY` начинается с тех же столбцов. Переносимый вариант — `ROW_NUMBER() = 1`.

```quiz
id: second-max
type: output
lang: sql
prompt: Что вернёт запрос?
code: |
  WITH employees(name, salary) AS (
      VALUES ('Анна', 300), ('Борис', 300), ('Вера', 200), ('Глеб', 100)
  )
  SELECT salary
  FROM (SELECT salary, DENSE_RANK() OVER (ORDER BY salary DESC) AS r FROM employees) t
  WHERE r = 2
  LIMIT 1;
answer: "200"
explain: |
  `DENSE_RANK` даёт 300 → 1, 300 → 1, 200 → 2. С `ROW_NUMBER` вторая строка была бы снова 300.
variants:
  - code: |
      WITH employees(name, salary) AS (
          VALUES ('Анна', 300), ('Борис', 300), ('Вера', 200), ('Глеб', 100)
      )
      SELECT salary
      FROM (SELECT salary, RANK() OVER (ORDER BY salary DESC) AS r FROM employees) t
      WHERE r = 3
      LIMIT 1;
    answer: "200"
    explain: |
      `RANK` пропускает номер после равных: 1, 1, 3, 4. Поэтому 200 получает ранг 3, а ранга 2 нет вовсе.
```

```quiz
id: self-join-manager
type: choice
prompt: "Таблица employees(id, name, salary, manager_id). Как найти сотрудников, которые получают больше своего руководителя?"
options:
  - "Соединить таблицу саму с собой: JOIN employees m ON m.id = e.manager_id WHERE e.salary > m.salary"
  - "GROUP BY manager_id HAVING salary > MAX(salary)"
  - "WHERE salary > manager_id"
  - "Это невозможно одним запросом"
answer: 0
explain: |
  Два псевдонима одной таблицы — две роли: сотрудник и руководитель.
```

```quiz
id: dup-delete
type: choice
prompt: "Как удалить дубли пользователей по email без учёта регистра, оставив запись с наименьшим id?"
options:
  - "DELETE … USING users keep WHERE lower(u.email) = lower(keep.email) AND u.id > keep.id"
  - "DELETE FROM users WHERE email IN (SELECT email FROM users GROUP BY email HAVING COUNT(*) > 1)"
  - "SELECT DISTINCT email FROM users"
  - "TRUNCATE users"
answer: 0
explain: |
  Удаление по `HAVING COUNT(*) > 1` сотрёт **все** копии, включая ту, которую нужно оставить.
```

```quiz
id: distinct-on-order
type: output
lang: sql
prompt: Что вернёт запрос? Введите id через запятую без пробелов.
code: |
  WITH orders(id, customer_id, created_at) AS (
      VALUES (1, 7, DATE '2026-03-02'), (2, 7, DATE '2026-03-01'),
             (3, 8, DATE '2026-03-05'), (4, 8, DATE '2026-03-05')
  )
  SELECT string_agg(id::text, ',' ORDER BY customer_id)
  FROM (
      SELECT DISTINCT ON (customer_id) customer_id, id
      FROM orders
      ORDER BY customer_id, created_at, id
  ) t;
answer: "2,3"
explain: |
  Для клиента 7 самый ранний — заказ 2 (1 марта). У клиента 8 даты равны, и решает `id` в `ORDER BY`: остаётся 3. Без `id` в сортировке выбор между 3 и 4 был бы произвольным.
```

::::

::::part Последовательности и периоды

### Сравнение с предыдущей строкой

«Изменение выручки к прошлому месяцу» — `LAG`:

```sql
SELECT month, revenue,
       revenue - LAG(revenue) OVER (ORDER BY month) AS diff
FROM monthly;
```

У первой строки предыдущей нет — `LAG` вернёт `NULL` (или значение по умолчанию третьим аргументом).

### Пустые периоды

Если в месяце не было продаж, `GROUP BY` такой месяц не покажет. Полный список строят `generate_series` и присоединяют данные через `LEFT JOIN` с `COALESCE(SUM(...), 0)`:

```sql
SELECT m::date AS month, COALESCE(SUM(o.total), 0) AS revenue
FROM generate_series(DATE '2026-01-01', DATE '2026-12-01', INTERVAL '1 month') m
LEFT JOIN orders o ON date_trunc('month', o.created_at) = m
GROUP BY m
ORDER BY m;
```

### Серии подряд («острова»)

«Самая длинная серия дней подряд, когда пользователь заходил» — задача на **острова**. Приём: у дней подряд разность «дата минус номер строки» одинакова.

```text
day         rn   day - rn
2026-03-01  1    2026-02-28
2026-03-02  2    2026-02-28   ← тот же остров
2026-03-03  3    2026-02-28
2026-03-07  4    2026-03-03   ← новый остров
```

Группировка по этой разности даёт острова, `COUNT(*)` — их длину. Перед этим дни делают уникальными (`DISTINCT`), иначе два входа за день сломают нумерацию.

:::level middle

### Производительность аналитических запросов

На больших таблицах интервьюер спросит про индексы и план. Условие по диапазону дат — индекс по `created_at`; `date_trunc('month', created_at) = …` в `WHERE` индекс не использует, лучше диапазон `created_at >= '2026-03-01' AND created_at < '2026-04-01'`. Оконные функции сортируют данные — индекс по `(partition, order)` может убрать сортировку. Тяжёлые отчёты считают заранее (материализованное представление, агрегатная таблица).

```quiz
id: sargable-month
type: choice
prompt: "Какое условие позволит использовать индекс по created_at для выборки заказов за март 2026?"
options:
  - "created_at >= '2026-03-01' AND created_at < '2026-04-01'"
  - "date_trunc('month', created_at) = '2026-03-01'"
  - "to_char(created_at, 'YYYY-MM') = '2026-03'"
  - "EXTRACT(MONTH FROM created_at) = 3"
answer: 0
explain: |
  Функция над столбцом прячет его значение от обычного индекса. Диапазон по самому столбцу индекс использует.
```

:::

```quiz
id: lag-first
type: output
lang: sql
prompt: Что вернёт запрос? Введите значения через запятую без пробелов, NULL замените словом null.
code: |
  WITH m(month, revenue) AS (VALUES (1, 100), (2, 150), (3, 120))
  SELECT string_agg(COALESCE((revenue - prev)::text, 'null'), ',' ORDER BY month)
  FROM (SELECT month, revenue, LAG(revenue) OVER (ORDER BY month) AS prev FROM m) t;
answer: "null,50,-30"
explain: |
  У первого месяца предыдущего нет, `LAG` даёт `NULL`, и разность тоже `NULL`.
```

```quiz
id: islands-count
type: output
lang: sql
prompt: Сколько островов (серий дней подряд) вернёт запрос?
code: |
  WITH visits(day) AS (
      VALUES (DATE '2026-03-01'), (DATE '2026-03-02'), (DATE '2026-03-04'),
             (DATE '2026-03-05'), (DATE '2026-03-06'), (DATE '2026-03-09')
  )
  SELECT COUNT(DISTINCT day - rn)
  FROM (SELECT day, (ROW_NUMBER() OVER (ORDER BY day))::int AS rn FROM visits) t;
answer: "3"
explain: |
  Серии: 1–2 марта, 4–6 марта и 9 марта. Внутри серии `day - rn` одинаково.
```

```quiz
id: empty-month
type: choice
prompt: "Отчёт по месяцам должен показывать и месяцы без продаж с нулём. Что нужно?"
options:
  - "generate_series для всех месяцев, LEFT JOIN с заказами и COALESCE(SUM(total), 0)"
  - "GROUP BY по месяцу — пустые месяцы появятся сами"
  - "HAVING SUM(total) >= 0"
  - "FULL JOIN orders с orders"
answer: 0
explain: |
  `GROUP BY` строит группы только из существующих строк.
```

::::

::::practice

```quiz
id: salary-task
type: sql
prompt: |
  Таблицы `departments(id, name)` и `employees(id, name, salary, department_id)`. Для каждого отдела выведите название и **вторую по величине различную** зарплату. Если в отделе меньше двух различных зарплат — `NULL`. Отделы без сотрудников тоже выводятся (с `NULL`). Сортировка по названию отдела.
setup: |
  CREATE TABLE departments (id int PRIMARY KEY, name text NOT NULL);
  CREATE TABLE employees (id int PRIMARY KEY, name text NOT NULL, salary int NOT NULL, department_id int REFERENCES departments(id));
  INSERT INTO departments VALUES (1, 'Склад'), (2, 'Разработка'), (3, 'Бухгалтерия'), (4, 'Маркетинг');
  INSERT INTO employees VALUES
      (1, 'Анна', 300, 2), (2, 'Борис', 300, 2), (3, 'Вера', 250, 2), (4, 'Глеб', 100, 2),
      (5, 'Дина', 120, 1), (6, 'Егор', 90, 1),
      (7, 'Жанна', 200, 3), (8, 'Зоя', 200, 3);
solution: |
  WITH ranked AS (
      SELECT department_id, salary,
             DENSE_RANK() OVER (PARTITION BY department_id ORDER BY salary DESC) AS r
      FROM employees
  )
  SELECT d.name, MAX(r.salary) AS second_salary
  FROM departments d
  LEFT JOIN ranked r ON r.department_id = d.id AND r.r = 2
  GROUP BY d.name
  ORDER BY d.name;
ordered: true
explain: |
  `DENSE_RANK` по отделу нумерует различные зарплаты: в разработке 300 → 1, 250 → 2. Условие `r.r = 2` стоит в `ON`, а не в `WHERE`, поэтому отделы без второй зарплаты не пропадают, а получают `NULL`. `MAX` сворачивает возможные равные строки ранга 2 в одну.
variants:
  - prompt: |
      Таблица `employees(id, name, salary, manager_id)`, `manager_id` ссылается на `employees(id)`. Выведите имя сотрудника, его зарплату, имя руководителя и зарплату руководителя для тех, кто получает **больше** своего руководителя. Сортировка по имени сотрудника.
    setup: |
      CREATE TABLE employees (id int PRIMARY KEY, name text NOT NULL, salary int NOT NULL, manager_id int REFERENCES employees(id));
      INSERT INTO employees VALUES
          (1, 'Ольга', 500, NULL),
          (2, 'Пётр', 600, 1),
          (3, 'Роман', 400, 1),
          (4, 'Соня', 450, 3),
          (5, 'Тимур', 400, 3);
    solution: |
      SELECT e.name, e.salary, m.name AS manager, m.salary AS manager_salary
      FROM employees e
      JOIN employees m ON m.id = e.manager_id
      WHERE e.salary > m.salary
      ORDER BY e.name;
    ordered: true
    explain: |
      Таблица соединяется сама с собой: `e` — сотрудник, `m` — его руководитель. Внутреннее соединение отбрасывает Ольгу без руководителя. Тимур получает столько же, сколько Роман, и строгое `>` его не берёт.
```

```quiz
id: dedupe-task
type: sql
prompt: |
  Таблица `users(id, email)`. В ней есть дубли email, отличающиеся регистром. Удалите дубли, **оставив для каждого email запись с наименьшим `id`**. Затем выведите `id` и `email` оставшихся пользователей, отсортированные по `id`.
setup: |
  CREATE TABLE users (id int PRIMARY KEY, email text NOT NULL);
  INSERT INTO users VALUES
      (1, 'ann@mail.ru'), (2, 'bob@mail.ru'), (3, 'Ann@Mail.ru'),
      (4, 'cid@mail.ru'), (5, 'BOB@mail.ru'), (6, 'ann@mail.ru');
solution: |
  DELETE FROM users u
  USING users keep
  WHERE lower(u.email) = lower(keep.email)
    AND u.id > keep.id;

  SELECT id, email FROM users ORDER BY id;
ordered: true
explain: |
  Строка удаляется, если у неё есть «близнец» с тем же email в нижнем регистре и меньшим `id`. У самой ранней записи такого близнеца нет, поэтому она остаётся. Удаление по `HAVING COUNT(*) > 1` стёрло бы все копии.
variants:
  - prompt: |
      Таблицы `customers(id, name)` и `orders(id, customer_id, created_at, total)`. Для каждого клиента с заказами выведите имя, дату и сумму **первого** заказа. Если в один момент сделано несколько заказов, первым считается заказ с меньшим `id`. Сортировка по имени.
    setup: |
      CREATE TABLE customers (id int PRIMARY KEY, name text NOT NULL);
      CREATE TABLE orders (id int PRIMARY KEY, customer_id int NOT NULL REFERENCES customers(id), created_at timestamp NOT NULL, total numeric(10, 2) NOT NULL);
      INSERT INTO customers VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера');
      INSERT INTO orders VALUES
          (10, 1, '2026-03-05 10:00', 500), (11, 1, '2026-03-01 09:00', 300),
          (12, 2, '2026-03-02 12:00', 900), (13, 2, '2026-03-02 12:00', 100),
          (14, 1, '2026-03-01 09:00', 700);
    solution: |
      SELECT c.name, f.created_at, f.total
      FROM (
          SELECT DISTINCT ON (customer_id) customer_id, created_at, total
          FROM orders
          ORDER BY customer_id, created_at, id
      ) f
      JOIN customers c ON c.id = f.customer_id
      ORDER BY c.name;
    ordered: true
    explain: |
      `DISTINCT ON (customer_id)` берёт первую строку каждого клиента в порядке `created_at, id`. У Анны два заказа в 09:00 1 марта — побеждает меньший `id` 11. Вера без заказов не попадает в результат из-за внутреннего соединения.
```

```quiz
id: streak-task
type: sql
prompt: |
  Таблица `logins(user_id, logged_at timestamp)` — входы пользователей, бывает несколько входов в день. Для каждого пользователя выведите `user_id` и длину **самой длинной серии дней подряд** с хотя бы одним входом. Сортировка по `user_id`.
setup: |
  CREATE TABLE logins (user_id int NOT NULL, logged_at timestamp NOT NULL);
  INSERT INTO logins VALUES
      (1, '2026-03-01 08:00'), (1, '2026-03-01 21:00'), (1, '2026-03-02 09:00'), (1, '2026-03-03 10:00'),
      (1, '2026-03-05 10:00'), (1, '2026-03-06 10:00'),
      (2, '2026-03-10 10:00'), (2, '2026-03-12 10:00'),
      (3, '2026-02-27 23:59'), (3, '2026-02-28 00:01'), (3, '2026-03-01 12:00'), (3, '2026-03-02 12:00');
solution: |
  WITH days AS (
      SELECT DISTINCT user_id, logged_at::date AS day
      FROM logins
  ),
  islands AS (
      SELECT user_id, day - (ROW_NUMBER() OVER (PARTITION BY user_id ORDER BY day))::int AS grp
      FROM days
  )
  SELECT user_id, MAX(len) AS longest
  FROM (SELECT user_id, grp, COUNT(*) AS len FROM islands GROUP BY user_id, grp) s
  GROUP BY user_id
  ORDER BY user_id;
ordered: true
explain: |
  Сначала входы сворачиваются до уникальных дней, иначе два входа 1 марта дали бы разные номера строк. У дней подряд `day - номер` одинаковый — это ключ острова. Длина острова — `COUNT(*)`, ответ — максимум по пользователю. У пользователя 3 серия переходит через конец февраля: вычитание дат это учитывает.
variants:
  - prompt: |
      Таблица `orders(id, created_at timestamp, total)`. Выведите для каждого месяца **с января по июнь 2026** первый день месяца (`date`), выручку (0, если продаж не было) и изменение к предыдущему месяцу (у января — `NULL`). Сортировка по месяцу.
    setup: |
      CREATE TABLE orders (id int PRIMARY KEY, created_at timestamp NOT NULL, total numeric(10, 2) NOT NULL);
      INSERT INTO orders VALUES
          (1, '2026-01-10 10:00', 100), (2, '2026-01-31 23:59', 50),
          (3, '2026-02-15 12:00', 200),
          (4, '2026-04-01 00:00', 80), (5, '2026-04-30 18:00', 20),
          (6, '2026-06-30 23:59', 300), (7, '2025-12-31 23:59', 999);
    solution: |
      WITH months AS (
          SELECT m::date AS month
          FROM generate_series(DATE '2026-01-01', DATE '2026-06-01', INTERVAL '1 month') m
      ),
      revenue AS (
          SELECT mo.month, COALESCE(SUM(o.total), 0) AS revenue
          FROM months mo
          LEFT JOIN orders o
                 ON o.created_at >= mo.month
                AND o.created_at < mo.month + INTERVAL '1 month'
          GROUP BY mo.month
      )
      SELECT month, revenue, revenue - LAG(revenue) OVER (ORDER BY month) AS diff
      FROM revenue
      ORDER BY month;
    ordered: true
    explain: |
      `generate_series` даёт все шесть месяцев, `LEFT JOIN` по диапазону дат присоединяет заказы, `COALESCE` превращает пустые месяцы в 0. `LAG` берёт выручку прошлого месяца, у января её нет. Заказ 31 декабря 2025 не попадает ни в один месяц.
```

::::

::::traps

- **Зерно результата** не определено — строки на заказ вместо строк на клиента.
- **Соединение «один ко многим» размножает строки** — суммы растут.
- **`JOIN` теряет строки без пары**; `LEFT JOIN` + `COUNT(*)` считает строку с `NULL`.
- **Условие на правую таблицу в `WHERE`** превращает `LEFT JOIN` во внутренний — ставьте его в `ON`.
- **`ROW_NUMBER`/`RANK`/`DENSE_RANK`** дают разный ответ при равных.
- **Удаление дублей по `HAVING`** стирает все копии.
- **`DISTINCT ON` без полного `ORDER BY`** — произвольный выбор среди равных.
- **Острова без `DISTINCT` по дням** — сломанная нумерация.
- **`GROUP BY` не создаёт пустых периодов**.

::::

::::summary

```quiz
id: sql-recall
type: recall
prompt: Как решать SQL-задачи на собеседовании?
answer: |
  **Подход:** определить зерно результата; уточнить строки без пары (`LEFT JOIN`), равные значения, `NULL`, пустые периоды, порядок; строить по шагам через CTE; проверять на маленьком примере (дубли после соединения «один ко многим»).
  **Классика:** N-я различная — `DENSE_RANK` (пусто → обернуть в скалярный подзапрос для `NULL`); сотрудник и руководитель — самосоединение; дубли — `GROUP BY … HAVING COUNT(*) > 1`, удаление `DELETE … USING` с `id > keep.id` или `ROW_NUMBER() > 1`; первая запись группы — `DISTINCT ON` с полным `ORDER BY` или `ROW_NUMBER() = 1`.
  **Периоды:** `LAG`/`LEAD` для сравнения с соседней строкой; пустые периоды — `generate_series` + `LEFT JOIN` + `COALESCE`; серии подряд — `DISTINCT` по дням, `day - ROW_NUMBER()` как ключ острова, `COUNT(*)` и `MAX`.
  **Middle:** диапазон по столбцу вместо функции в `WHERE`, индекс под окно, предрасчёт тяжёлых отчётов.
```

::::

::::test

```quiz
id: test-grain
type: choice
part: "Как решать SQL-задачу"
prompt: "Задача: «средний чек каждого клиента». Что будет ошибкой?"
options:
  - "Вывести строку на каждый заказ со средним по всем заказам"
  - "GROUP BY customer_id и AVG(total)"
  - "Сначала отфильтровать отменённые заказы, если так договорились"
  - "Отсортировать результат"
answer: 0
explain: |
  Зерно «каждого клиента» — строка на клиента.
```

```quiz
id: test-count-left
type: output
lang: sql
part: "Как решать SQL-задачу"
prompt: Что вернёт запрос? Введите числа через запятую без пробелов.
code: |
  WITH customers(id) AS (VALUES (1), (2)),
       orders(id, customer_id) AS (VALUES (10, 1), (11, 1))
  SELECT string_agg(cnt::text, ',' ORDER BY id)
  FROM (
      SELECT c.id, COUNT(*) AS cnt
      FROM customers c LEFT JOIN orders o ON o.customer_id = c.id
      GROUP BY c.id
  ) t;
answer: "2,1"
explain: |
  У клиента 2 заказов нет, но строка с `NULL` после `LEFT JOIN` есть, и `COUNT(*)` её считает. `COUNT(o.id)` дал бы 0.
```

```quiz
id: test-where-left
type: choice
part: "Как решать SQL-задачу"
prompt: "Запрос: customers c LEFT JOIN orders o ON o.customer_id = c.id WHERE o.status = 'paid'. Почему пропали клиенты без заказов?"
options:
  - "У них o.status = NULL, и условие в WHERE их отбрасывает; условие нужно перенести в ON"
  - "LEFT JOIN не работает со строками"
  - "Нужно было RIGHT JOIN"
  - "Они не пропадают"
answer: 0
explain: |
  Условие на правую таблицу в `WHERE` превращает `LEFT JOIN` во внутренний.
```

```quiz
id: test-cte
type: choice
part: "Как решать SQL-задачу"
prompt: "Зачем на собеседовании писать сложный запрос через несколько CTE?"
options:
  - "Каждый шаг понятен и проверяется отдельно, интервьюеру легче следить за ходом мысли"
  - "CTE всегда быстрее подзапросов"
  - "Без CTE нельзя использовать оконные функции"
  - "Так требует стандарт SQL"
answer: 0
explain: |
  В PostgreSQL 12+ обычные CTE встраиваются в запрос оптимизатором, так что читаемость почти ничего не стоит.
```

```quiz
id: test-rank-kinds
type: output
lang: sql
part: "Классика: ранги, дубли, самосоединение"
prompt: Что вернёт запрос? Введите ранги через запятую без пробелов.
code: |
  WITH s(v) AS (VALUES (90), (100), (100), (80))
  SELECT string_agg(r::text, ',' ORDER BY v DESC)
  FROM (SELECT v, RANK() OVER (ORDER BY v DESC) AS r FROM s) t;
answer: "1,1,3,4"
explain: |
  `RANK` пропускает номер после равных. `DENSE_RANK` дал бы 1,1,2,3.
```

```quiz
id: test-second-null
type: choice
part: "Классика: ранги, дубли, самосоединение"
prompt: "Запрос «вторая различная зарплата» через WHERE r = 2 вернул пустой результат, а нужен NULL. Как исправить?"
options:
  - "Обернуть в скалярный подзапрос: SELECT (SELECT … WHERE r = 2 LIMIT 1) AS second"
  - "Добавить ORDER BY"
  - "Заменить DENSE_RANK на COUNT"
  - "Это невозможно"
answer: 0
explain: |
  Скалярный подзапрос без строк даёт `NULL`, а внешний `SELECT` всегда возвращает одну строку.
```

```quiz
id: test-find-dups
type: output
lang: sql
part: "Классика: ранги, дубли, самосоединение"
prompt: Что вернёт запрос?
code: |
  WITH users(id, email) AS (
      VALUES (1, 'a@x'), (2, 'b@x'), (3, 'A@x'), (4, 'c@x'), (5, 'b@x')
  )
  SELECT COUNT(*)
  FROM (SELECT lower(email) FROM users GROUP BY lower(email) HAVING COUNT(*) > 1) d;
answer: "2"
explain: |
  Дубли есть у `a@x` (без учёта регистра — 2 записи) и `b@x`. Запрос считает адреса с дублями, а не лишние записи.
```

```quiz
id: test-self-alias
type: choice
part: "Классика: ранги, дубли, самосоединение"
prompt: "Зачем в самосоединении нужны два разных псевдонима одной таблицы?"
options:
  - "Они обозначают две роли строки (сотрудник и руководитель), и без них столбцы неоднозначны"
  - "PostgreSQL требует псевдоним для любой таблицы"
  - "Чтобы запрос выполнялся дважды"
  - "Псевдонимы не нужны"
answer: 0
explain: |
  `e.salary` и `m.salary` — зарплаты разных людей из одной таблицы.
```

```quiz
id: test-distinct-on
type: choice
part: "Классика: ранги, дубли, самосоединение"
prompt: "Что обязательно для правильного DISTINCT ON (customer_id)?"
options:
  - "ORDER BY, начинающийся с customer_id, и затем столбцы, задающие, какая строка «первая»"
  - "GROUP BY customer_id"
  - "Индекс по customer_id"
  - "LIMIT 1"
answer: 0
explain: |
  Без дополнительной сортировки PostgreSQL вернёт произвольную строку группы.
```

```quiz
id: test-lag-default
type: choice
part: "Последовательности и периоды"
prompt: "Что вернёт LAG(revenue) для первой строки окна?"
options:
  - "NULL, если не задано значение по умолчанию третьим аргументом"
  - "0"
  - "Значение последней строки"
  - "Ошибку"
answer: 0
explain: |
  `LAG(revenue, 1, 0)` вернул бы 0.
```

```quiz
id: test-series
type: output
lang: sql
part: "Последовательности и периоды"
prompt: Сколько строк вернёт запрос?
code: |
  SELECT COUNT(*)
  FROM generate_series(DATE '2026-01-01', DATE '2026-06-01', INTERVAL '1 month');
answer: "6"
explain: |
  С января по июнь включительно — 6 первых чисел месяца.
```

```quiz
id: test-island-key
type: choice
part: "Последовательности и периоды"
prompt: "Почему для поиска серий дней подряд берут day - ROW_NUMBER()?"
options:
  - "У дней подряд день и номер растут на 1 одновременно, поэтому разность одинакова внутри серии и меняется на разрыве"
  - "Так дни сортируются"
  - "ROW_NUMBER удаляет дубли"
  - "Это случайный приём"
answer: 0
explain: |
  Разрыв в датах при непрерывной нумерации меняет разность — начинается новый остров.
```

```quiz
id: test-island-distinct
type: choice
part: "Последовательности и периоды"
prompt: "Пользователь заходил дважды 1 марта и один раз 2 марта. Что сломается в поиске серий без DISTINCT по дням?"
options:
  - "Два входа 1 марта получат разные номера, и серия разобьётся на разные острова"
  - "Ничего"
  - "Запрос упадёт с ошибкой"
  - "Серия станет длиннее на 1 и это верно"
answer: 0
explain: |
  Номера 1, 2, 3 против дат 1, 1, 2 марта дают разности 28.02, 27.02, 27.02 — уже два острова.
```

```quiz
id: test-trunc-index
type: choice
part: "Последовательности и периоды"
level: middle
prompt: "Почему WHERE date_trunc('day', created_at) = '2026-03-01' медленный на большой таблице с индексом по created_at?"
options:
  - "Функция над столбцом не даёт использовать обычный индекс; нужен диапазон по created_at"
  - "date_trunc очень медленная функция"
  - "Индекс не работает с датами"
  - "Он не медленный"
answer: 0
explain: |
  Либо диапазон `>= '2026-03-01' AND < '2026-03-02'`, либо индекс по выражению.
```

```quiz
id: test-matview
type: choice
part: "Последовательности и периоды"
level: middle
prompt: "Отчёт по выручке за все годы считается 40 секунд, а смотрят его сотни раз в день. Что предложить?"
options:
  - "Предрасчёт: материализованное представление или агрегатная таблица, обновляемая по расписанию"
  - "Увеличить таймаут"
  - "Убрать ORDER BY"
  - "Считать отчёт в браузере"
answer: 0
explain: |
  Данные за прошлые периоды не меняются — их незачем пересчитывать на каждый просмотр.
```

::::
