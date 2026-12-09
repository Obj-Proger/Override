---
id: pg.queries.subqueries
title: Подзапросы, CTE, CASE и UNION
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 4
requires: [pg.queries.grouping]
quickCheck: [scalar-avg, not-in-null, exists-semi, union-all]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-two-steps
type: choice
prompt: Нужно найти заказы дороже среднего. Почему одним простым WHERE total > AVG(total) не обойтись?
options:
  - "Агрегаты запрещены в WHERE: сначала нужно посчитать среднее, а потом сравнить с ним каждую строку"
  - "AVG не работает с деньгами"
  - "Можно обойтись, так и пишут"
  - "WHERE не умеет сравнивать числа"
answer: 0
explain: |
  Задача в два шага: посчитать одно число по всей таблице и использовать его в фильтре. Для этого нужен запрос внутри запроса.
```

::::

::::part Подзапросы

### Запрос внутри запроса

**Подзапрос** — `SELECT` в скобках внутри другого запроса. Он может вернуть одно значение, список или целую таблицу — и в зависимости от этого используется в разных местах.

### Скалярный подзапрос

Возвращает **одно значение** (одну строку и один столбец) и стоит там, где ожидается число или строка:

```sql
SELECT id, total
FROM orders
WHERE total > (SELECT AVG(total) FROM orders);
```

Сначала считается среднее, потом каждая строка сравнивается с ним. Если подзапрос вернёт больше одной строки, будет ошибка «more than one row returned by a subquery».

### IN с подзапросом

Возвращает **список значений** одного столбца:

```sql
-- клиенты, у которых есть заказы дороже 1000
SELECT name
FROM customers
WHERE id IN (SELECT customer_id FROM orders WHERE total > 1000);
```

### EXISTS

`EXISTS (подзапрос)` истинно, если подзапрос вернул **хотя бы одну строку**. Что именно он вернул — неважно, поэтому пишут `SELECT 1`:

```sql
SELECT c.name
FROM customers c
WHERE EXISTS (
    SELECT 1 FROM orders o
    WHERE o.customer_id = c.id AND o.total > 1000
);
```

Подзапрос ссылается на `c.id` из внешнего запроса — это **коррелированный** подзапрос: логически он выполняется для каждой строки внешнего. Аналог в LINQ — `customers.Where(c => orders.Any(o => o.CustomerId == c.Id && o.Total > 1000))`.

### NOT EXISTS против NOT IN

Найти клиентов без заказов можно тремя способами: anti-join через LEFT JOIN, `NOT EXISTS` и `NOT IN`. С `NOT IN` есть опасная ловушка:

```sql
-- если среди customer_id есть хоть один NULL, результат будет пустым!
SELECT name FROM customers
WHERE id NOT IN (SELECT customer_id FROM orders);
```

`id NOT IN (1, 2, NULL)` — это `id <> 1 AND id <> 2 AND id <> NULL`, а последнее всегда «неизвестно». Заказ без клиента — и запрос молча возвращает ноль строк. `NOT EXISTS` такой проблемы не имеет, поэтому для «нет ни одного» используйте его:

```sql
SELECT c.name FROM customers c
WHERE NOT EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id);
```

### Подзапрос в FROM

Подзапрос может играть роль таблицы — его называют **производной таблицей**. Ей дают псевдоним: до PostgreSQL 16 без него запрос не выполнится, да и читать проще:

```sql
SELECT AVG(spent)
FROM (
    SELECT customer_id, SUM(total) AS spent
    FROM orders
    GROUP BY customer_id
) AS per_customer;
```

Так считают «агрегат от агрегата»: средняя сумма покупок на клиента.

```quiz
id: scalar-avg
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH orders(id, total) AS (VALUES (1, 100), (2, 400), (3, 250), (4, 50))
  SELECT COUNT(*) FROM orders WHERE total > (SELECT AVG(total) FROM orders);
answer: "2"
explain: |
  Среднее — (100 + 400 + 250 + 50) / 4 = 200. Больше него только 400 и 250.
variants:
  - code: |
      WITH orders(id, total) AS (VALUES (1, 100), (2, 400), (3, 250), (4, 50))
      SELECT id FROM orders WHERE total = (SELECT MAX(total) FROM orders);
    answer: "2"
    prompt: Что вернёт запрос? Введите id.
    explain: |
      Скалярный подзапрос находит максимум — 400, а внешний запрос выбирает строку с этой суммой.
```

```quiz
id: not-in-null
type: output
lang: sql
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера')),
       orders(id, customer_id) AS (VALUES (10, 1), (11, NULL))
  SELECT COUNT(*) FROM customers WHERE id NOT IN (SELECT customer_id FROM orders);
answer: "0"
explain: |
  В списке есть `NULL`, поэтому `id <> NULL` для любого клиента — «неизвестно», и ни одна строка не проходит. Борис и Вера без заказов потерялись. `NOT EXISTS` вернул бы их.
variants:
  - code: |
      WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера')),
           orders(id, customer_id) AS (VALUES (10, 1), (11, NULL))
      SELECT COUNT(*) FROM customers c
      WHERE NOT EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id);
    answer: "2"
    explain: |
      `NOT EXISTS` проверяет, нашлась ли хоть одна строка. Для Бориса и Веры не нашлось ни одной, и `NULL` в заказе этому не мешает.
```

```quiz
id: exists-semi
type: choice
prompt: Почему внутри EXISTS обычно пишут SELECT 1?
options:
  - "EXISTS проверяет только, есть ли строки, а значения столбцов не важны"
  - "Иначе EXISTS вернёт ошибку"
  - "SELECT 1 возвращает ровно одну строку"
  - "Так подзапрос выполняется один раз"
answer: 0
explain: |
  Можно написать и `SELECT *`, результат будет тем же. `SELECT 1` просто показывает читателю, что значения не используются.
variants:
  - prompt: Чем коррелированный подзапрос отличается от обычного?
    options:
      - "Он ссылается на столбцы внешнего запроса и логически вычисляется для каждой его строки"
      - "Он всегда возвращает одно значение"
      - "Он стоит только во FROM"
      - "Он выполняется в отдельной транзакции"
    answer: 0
    explain: |
      В `EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id)` подзапрос зависит от `c.id` — текущего клиента внешнего запроса.
```

::::

::::part CTE — WITH

### Именованные подзапросы

Когда подзапросов несколько и они вложены друг в друга, запрос становится нечитаемым. **CTE** (Common Table Expression, обобщённое табличное выражение) позволяет дать подзапросу имя и вынести его наверх:

```sql
WITH per_customer AS (
    SELECT customer_id, SUM(total) AS spent
    FROM orders
    GROUP BY customer_id
),
big AS (
    SELECT customer_id FROM per_customer WHERE spent > 1000
)
SELECT c.name
FROM customers c
JOIN big b ON b.customer_id = c.id;
```

- Каждое выражение в `WITH` — как временная таблица, видимая только в этом запросе.
- Следующее выражение может использовать предыдущие (`big` читает `per_customer`).
- Запрос читается сверху вниз, шаг за шагом, — как цепочка переменных в C#.

С PostgreSQL 12 оптимизатор может встраивать CTE в основной запрос, как обычный подзапрос, поэтому по скорости разницы обычно нет. Если нужно, чтобы CTE посчитался один раз и отдельно, пишут `WITH name AS MATERIALIZED (…)`.

### Рекурсивные CTE

`WITH RECURSIVE` обходит иерархии: дерево категорий, оргструктуру, цепочку руководителей. Устроен как рекурсия: **базовая часть** + **рекурсивная часть**, которая ссылается на сам CTE:

```sql
WITH RECURSIVE chain AS (
    SELECT id, name, manager_id, 1 AS depth
    FROM employees WHERE name = 'Роман'          -- база: с кого начинаем
    UNION ALL
    SELECT e.id, e.name, e.manager_id, c.depth + 1
    FROM employees e
    JOIN chain c ON e.id = c.manager_id          -- шаг: руководитель предыдущего
)
SELECT name, depth FROM chain;
```

Шаг повторяется, пока он возвращает новые строки. Если в данных есть цикл, рекурсия не закончится — защищаются ограничением глубины (`WHERE c.depth < 100`).

```quiz
id: cte-out
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH orders(customer_id, total) AS (VALUES (1, 700), (1, 600), (2, 300), (3, 1500)),
  per_customer AS (
      SELECT customer_id, SUM(total) AS spent FROM orders GROUP BY customer_id
  )
  SELECT COUNT(*) FROM per_customer WHERE spent > 1000;
answer: "2"
explain: |
  Суммы по клиентам: 1300, 300, 1500. Больше 1000 у двоих. CTE `per_customer` — шаг с группировкой, внешний запрос фильтрует его результат.
```

```quiz
id: recursive-out
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH RECURSIVE n(x) AS (
      SELECT 1
      UNION ALL
      SELECT x * 2 FROM n WHERE x < 50
  )
  SELECT MAX(x) FROM n;
answer: "64"
explain: |
  База — 1, каждый шаг удваивает: 1, 2, 4, 8, 16, 32, 64. На строке 64 условие `x < 50` ложно, новых строк нет, и рекурсия останавливается.
variants:
  - code: |
      WITH RECURSIVE n(x) AS (
          SELECT 1
          UNION ALL
          SELECT x + 3 FROM n WHERE x < 10
      )
      SELECT COUNT(*) FROM n;
    answer: "4"
    explain: |
      Строки 1, 4, 7, 10. На 10 условие `x < 10` ложно, рекурсия заканчивается. Всего 4 строки.
```

::::

::::part CASE и операции над множествами

### CASE — условие внутри запроса

`CASE` — это `switch`-выражение SQL. Он вычисляет значение по условиям:

```sql
SELECT id, total,
       CASE
           WHEN total >= 1000 THEN 'крупный'
           WHEN total >= 300  THEN 'средний'
           ELSE 'мелкий'
       END AS size
FROM orders;
```

- Условия проверяются по порядку, срабатывает **первое** истинное.
- Без `ELSE` для неподходящих строк будет `NULL`.
- `CASE` можно использовать везде, где ожидается значение: в `SELECT`, `ORDER BY`, внутри агрегатов (`SUM(CASE WHEN … THEN total ELSE 0 END)`).

### UNION, INTERSECT, EXCEPT

Эти операции объединяют **результаты** двух запросов, как операции над множествами в LINQ:

- `UNION` — строки из обоих запросов **без повторов** (`Union`);
- `UNION ALL` — все строки **с повторами** (`Concat`);
- `INTERSECT` — строки, которые есть в обоих (`Intersect`);
- `EXCEPT` — строки первого, которых нет во втором (`Except`).

Требования: одинаковое число столбцов и совместимые типы. Имена столбцов берутся из первого запроса, `ORDER BY` пишется один раз в конце.

`UNION` убирает повторы, а для этого сортирует или хеширует весь результат. Если повторов быть не может или они нужны, пишите `UNION ALL` — это быстрее.

Чем это отличается от JOIN: JOIN добавляет **столбцы** (склеивает строки по горизонтали), UNION добавляет **строки** (дописывает результат одного запроса под другим).

```quiz
id: union-all
type: output
lang: sql
prompt: Что вернёт запрос? Введите два числа через пробел.
code: |
  WITH a(x) AS (VALUES (1), (2), (2), (3)),
       b(x) AS (VALUES (2), (3), (4))
  SELECT (SELECT COUNT(*) FROM (SELECT x FROM a UNION SELECT x FROM b) t),
         (SELECT COUNT(*) FROM (SELECT x FROM a UNION ALL SELECT x FROM b) t);
answer: "4 7"
explain: |
  `UNION` убирает повторы: 1, 2, 3, 4. `UNION ALL` оставляет все строки: 4 + 3 = 7.
variants:
  - code: |
      WITH a(x) AS (VALUES (1), (2), (2), (3)),
           b(x) AS (VALUES (2), (3), (4))
      SELECT (SELECT COUNT(*) FROM (SELECT x FROM a INTERSECT SELECT x FROM b) t),
             (SELECT COUNT(*) FROM (SELECT x FROM a EXCEPT SELECT x FROM b) t);
    answer: "2 1"
    explain: |
      Общие значения — 2 и 3. В первом наборе, но не во втором — только 1. Как и `UNION`, эти операции убирают повторы.
```

```quiz
id: case-out
type: output
lang: sql
prompt: Что вернёт запрос? Введите результат как есть.
code: |
  WITH orders(total) AS (VALUES (1200), (300), (50), (999))
  SELECT string_agg(
      CASE WHEN total >= 1000 THEN 'L' WHEN total >= 300 THEN 'M' ELSE 'S' END,
      '' ORDER BY total)
  FROM orders;
answer: "SMML"
explain: |
  По возрастанию суммы: 50 → S, 300 → M, 999 → M, 1200 → L. Срабатывает первое истинное условие.
variants:
  - code: |
      WITH orders(total) AS (VALUES (1200), (300), (50))
      SELECT string_agg(COALESCE(CASE WHEN total >= 300 THEN 'big' END, 'нет'), ',' ORDER BY total)
      FROM orders;
    answer: "нет,big,big"
    explain: |
      Без `ELSE` для 50 `CASE` вернул `NULL`, и `COALESCE` заменил его на «нет».
```

```quiz
id: join-vs-union
type: choice
prompt: Чем UNION отличается от JOIN?
options:
  - "UNION дописывает строки одного результата под другим, JOIN добавляет к строкам столбцы другой таблицы"
  - "Ничем, это синонимы"
  - "UNION работает только с одной таблицей"
  - "JOIN убирает повторы, UNION — нет"
answer: 0
explain: |
  UNION — объединение множеств строк с одинаковыми столбцами. JOIN — склейка строк разных таблиц по условию.
```

:::level middle

### Подзапрос или JOIN

Оптимизатор PostgreSQL умеет превращать `IN` и `EXISTS` в соединения (semi-join и anti-join), так что по скорости они обычно равны JOIN. Выбирают по смыслу: если нужны столбцы второй таблицы — JOIN; если нужно только проверить наличие — `EXISTS`, он не размножает строки.

### LATERAL

`JOIN LATERAL (подзапрос)` позволяет подзапросу в `FROM` ссылаться на строку слева — как коррелированный подзапрос, но возвращающий несколько строк и столбцов. Классика — «3 последних заказа каждого клиента»:

```sql
SELECT c.name, o.id, o.created_at
FROM customers c
CROSS JOIN LATERAL (
    SELECT id, created_at FROM orders
    WHERE customer_id = c.id
    ORDER BY created_at DESC
    LIMIT 3
) o;
```

```quiz
id: lateral
type: choice
level: middle
prompt: Для чего используют JOIN LATERAL?
options:
  - "Чтобы подзапрос во FROM мог ссылаться на текущую строку левой таблицы — например, взять N последних заказов каждого клиента"
  - "Чтобы соединить таблицы без условия"
  - "Чтобы выполнить подзапрос в отдельной транзакции"
  - "Чтобы убрать повторяющиеся строки"
answer: 0
explain: |
  Обычный подзапрос во FROM не видит других таблиц запроса. LATERAL видит и выполняется для каждой строки слева.
```

:::

::::

::::practice

```quiz
id: above-avg-task
type: sql
prompt: |
  Таблица `products(id, title, category, price)`. Выведите названия товаров, которые дороже **среднего по своей категории**. Отсортируйте по названию.
setup: |
  CREATE TABLE products (id int PRIMARY KEY, title text, category text, price numeric(10, 2));
  INSERT INTO products VALUES
      (1, 'Чайник', 'кухня', 2500), (2, 'Кружка', 'кухня', 450), (3, 'Тостер', 'кухня', 3200),
      (4, 'Лампа', 'свет', 1200), (5, 'Торшер', 'свет', 5400), (6, 'Ночник', 'свет', 800);
solution: |
  SELECT p.title
  FROM products p
  WHERE p.price > (
      SELECT AVG(x.price) FROM products x WHERE x.category = p.category
  )
  ORDER BY p.title;
explain: |
  Коррелированный подзапрос считает среднее для категории текущего товара: кухня — 2050, свет — 2466.67. Дороже среднего — Тостер, Торшер и Чайник. Можно решить и через CTE со средними по категориям и JOIN.
variants:
  - prompt: |
      Таблица `products(id, title, category, price)`. Для каждого товара выведите название и ценовую группу: `'дорогой'` от 3000, `'средний'` от 1000, иначе `'дешёвый'`. Отсортируйте по цене по убыванию.
    solution: |
      SELECT title,
             CASE
                 WHEN price >= 3000 THEN 'дорогой'
                 WHEN price >= 1000 THEN 'средний'
                 ELSE 'дешёвый'
             END
      FROM products
      ORDER BY price DESC;
    ordered: true
    explain: |
      `CASE` проверяет условия по порядку, поэтому условие «от 3000» стоит первым: иначе дорогие товары попали бы в группу «средний».
```

```quiz
id: not-exists-task
type: sql
prompt: |
  Таблицы `customers(id, name)` и `orders(id, customer_id, total)`. Выведите имена клиентов, у которых **нет ни одного** заказа. Учтите, что в `orders` есть заказы без клиента (`customer_id` равен `NULL`). Отсортируйте по имени.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text);
  CREATE TABLE orders (id int PRIMARY KEY, customer_id int REFERENCES customers(id), total numeric(10, 2));
  INSERT INTO customers VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера'), (4, 'Глеб');
  INSERT INTO orders VALUES (10, 1, 500), (11, 3, 900), (12, NULL, 300);
solution: |
  SELECT c.name
  FROM customers c
  WHERE NOT EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id)
  ORDER BY c.name;
explain: |
  `NOT IN (SELECT customer_id FROM orders)` вернул бы пустой результат из-за заказа с `NULL`. `NOT EXISTS` и anti-join через LEFT JOIN работают правильно.
variants:
  - prompt: |
      Таблицы `customers(id, name)` и `orders(id, customer_id, total)`. Выведите один список «участников»: имена всех клиентов и строку `'аноним'` для каждого заказа без клиента. Повторы сохраняйте. Отсортируйте по имени.
    solution: |
      SELECT name FROM customers
      UNION ALL
      SELECT 'аноним' FROM orders WHERE customer_id IS NULL
      ORDER BY 1;
    explain: |
      `UNION ALL` дописывает строки второго запроса под первым и не убирает повторы. `ORDER BY` пишется один раз — для всего результата.
```

::::

::::traps

- **Скалярный подзапрос должен вернуть одну строку**, иначе ошибка.
- **`NOT IN` с `NULL` в подзапросе возвращает пустоту.** Используйте `NOT EXISTS`.
- **Производной таблице во `FROM` дают псевдоним** (до PostgreSQL 16 — обязательно).
- **CTE не обязательно материализуется** — с PostgreSQL 12 оптимизатор может его встроить.
- **Рекурсивному CTE нужно условие остановки**; при циклах в данных — ограничение глубины.
- **`CASE` берёт первое истинное условие**, без `ELSE` — `NULL`.
- **`UNION` убирает повторы и дороже**, `UNION ALL` — нет.
- **JOIN добавляет столбцы, UNION — строки.**

::::

::::summary

```quiz
id: subqueries-recall
type: recall
prompt: Какие бывают подзапросы, что такое CTE, CASE и операции над множествами?
answer: |
  **Подзапросы:** скалярный — одно значение (`WHERE total > (SELECT AVG(total) …)`), иначе ошибка; `IN (SELECT …)` — список; `EXISTS` — есть ли строки (`SELECT 1`); коррелированный ссылается на внешний запрос; во `FROM` — производная таблица с псевдонимом, «агрегат от агрегата».
  **NOT IN и NULL:** `NULL` в списке — пустой результат; для «нет ни одного» — `NOT EXISTS` или anti-join.
  **CTE:** `WITH имя AS (…)` — именованные шаги, читаются сверху вниз; с PG 12 могут встраиваться, `MATERIALIZED` — посчитать отдельно. `WITH RECURSIVE` — база `UNION ALL` шаг, для иерархий; нужно условие остановки.
  **CASE:** `CASE WHEN … THEN … ELSE … END`, первое истинное условие, без ELSE — NULL; в SELECT, ORDER BY, агрегатах.
  **Множества:** `UNION` (без повторов), `UNION ALL` (быстрее, с повторами), `INTERSECT`, `EXCEPT`; одинаковые столбцы, один ORDER BY в конце. JOIN — столбцы, UNION — строки.
  **Middle:** IN/EXISTS превращаются в semi/anti-join; `LATERAL` — подзапрос видит строку слева (N последних заказов клиента).
```

::::

::::test

```quiz
id: test-scalar-error
type: choice
part: "Подзапросы"
prompt: Что произойдёт, если скалярный подзапрос в WHERE total > (SELECT total FROM orders WHERE customer_id = 1) вернёт три строки?
options:
  - "Ошибка: подзапрос, используемый как значение, вернул больше одной строки"
  - "Сравнение пройдёт с первой строкой"
  - "Сравнение пройдёт с максимальной"
  - "Запрос вернёт пустой результат"
answer: 0
explain: |
  Скалярный подзапрос обязан вернуть не больше одной строки. Для сравнения со списком есть `IN`, `ANY`, `ALL` или агрегат в подзапросе.
```

```quiz
id: test-exists-out
type: output
lang: sql
part: "Подзапросы"
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH customers(id) AS (VALUES (1), (2), (3), (4)),
       orders(customer_id, total) AS (VALUES (1, 500), (1, 1500), (3, 200), (4, 1200))
  SELECT COUNT(*) FROM customers c
  WHERE EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id AND o.total > 1000);
answer: "2"
explain: |
  Заказы дороже 1000 есть у клиентов 1 и 4. Клиент 1 считается один раз, хотя у него два заказа: `EXISTS` не размножает строки.
```

```quiz
id: test-not-exists
type: choice
part: "Подзапросы"
prompt: Почему для поиска клиентов без заказов лучше NOT EXISTS, чем NOT IN (SELECT customer_id FROM orders)?
options:
  - "Если в orders.customer_id есть NULL, NOT IN вернёт пустой результат"
  - "NOT IN не работает с подзапросами"
  - "NOT EXISTS всегда в 10 раз быстрее"
  - "NOT IN находит клиентов с заказами"
answer: 0
explain: |
  `x NOT IN (…, NULL)` никогда не бывает истинным. `NOT EXISTS` проверяет наличие строк и не зависит от `NULL`.
```

```quiz
id: test-derived-alias
type: find-bug
lang: sql
part: "Подзапросы"
prompt: Запрос падает с ошибкой «more than one row returned by a subquery used as an expression». В какой строке ошибка?
code: |
  SELECT c.name,
         (SELECT o.total FROM orders o WHERE o.customer_id = c.id) AS spent
  FROM customers c;
answer: 2
explain: |
  У клиента с несколькими заказами скалярный подзапрос возвращает несколько строк. Нужен агрегат: `(SELECT SUM(o.total) FROM orders o WHERE o.customer_id = c.id)`.
```

```quiz
id: test-cte-what
type: choice
part: "CTE — WITH"
prompt: Что такое CTE (WITH … AS)?
options:
  - "Именованный подзапрос, который можно использовать в основном запросе и в следующих CTE"
  - "Постоянная таблица, которая сохраняется в базе"
  - "Индекс по нескольким столбцам"
  - "Хранимая процедура"
answer: 0
explain: |
  CTE видно только внутри одного запроса. Он делает сложный запрос читаемым: шаги идут сверху вниз.
```

```quiz
id: test-recursive-parts
type: multi
part: "CTE — WITH"
prompt: Что входит в рекурсивный CTE?
options:
  - "Базовая часть — начальные строки"
  - "Рекурсивная часть, которая ссылается на сам CTE"
  - "UNION ALL (или UNION) между ними"
  - "Обязательный ORDER BY"
answer: [0, 1, 2]
explain: |
  Рекурсивная часть повторяется, пока возвращает новые строки. Сортировка для рекурсии не нужна.
```

```quiz
id: test-recursive-count
type: output
lang: sql
part: "CTE — WITH"
prompt: Что вернёт запрос? Введите число.
code: |
  WITH RECURSIVE n(x) AS (
      SELECT 1
      UNION ALL
      SELECT x + 1 FROM n WHERE x < 5
  )
  SELECT SUM(x) FROM n;
answer: "15"
explain: |
  Строки 1, 2, 3, 4, 5. На пятёрке условие ложно, рекурсия останавливается. Сумма — 15.
```

```quiz
id: test-case-order
type: output
lang: sql
part: "CASE и операции над множествами"
prompt: Что вернёт запрос? Введите результат как есть.
code: |
  SELECT CASE
             WHEN 750 >= 300 THEN 'средний'
             WHEN 750 >= 500 THEN 'выше среднего'
             ELSE 'мелкий'
         END;
answer: "средний"
explain: |
  `CASE` проверяет условия по порядку и останавливается на первом истинном. До второго условия дело не доходит, поэтому условия пишут от самого строгого к самому общему.
```

```quiz
id: test-union-cols
type: choice
part: "CASE и операции над множествами"
prompt: Какое требование обязательно для запросов, объединяемых через UNION?
options:
  - "Одинаковое число столбцов и совместимые типы"
  - "Одинаковые имена таблиц"
  - "Одинаковое число строк"
  - "Наличие ORDER BY в каждом запросе"
answer: 0
explain: |
  Строки второго запроса дописываются под первым, поэтому столбцы должны совпадать по количеству и типу. Имена берутся из первого запроса.
```

```quiz
id: test-union-speed
type: choice
part: "CASE и операции над множествами"
prompt: Почему UNION ALL работает быстрее UNION?
options:
  - "UNION убирает повторы и для этого сортирует или хеширует весь результат, а UNION ALL — нет"
  - "UNION ALL использует индексы, а UNION — нет"
  - "UNION выполняет запросы последовательно, UNION ALL — параллельно"
  - "Они работают одинаково"
answer: 0
explain: |
  Если повторов быть не может или они нужны, `UNION ALL` экономит лишнюю работу.
```

```quiz
id: test-except
type: output
lang: sql
part: "CASE и операции над множествами"
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH a(x) AS (VALUES (1), (2), (3), (4)),
       b(x) AS (VALUES (2), (4), (6))
  SELECT string_agg(x::text, ',' ORDER BY x) FROM (SELECT x FROM a EXCEPT SELECT x FROM b) t;
answer: "1,3"
explain: |
  `EXCEPT` оставляет строки первого запроса, которых нет во втором.
variants:
  - code: |
      WITH a(x) AS (VALUES (1), (2), (3), (4)),
           b(x) AS (VALUES (2), (4), (6))
      SELECT string_agg(x::text, ',' ORDER BY x) FROM (SELECT x FROM a INTERSECT SELECT x FROM b) t;
    answer: "2,4"
    explain: |
      `INTERSECT` оставляет строки, которые есть в обоих запросах.
```

```quiz
id: test-lateral
type: choice
part: "CASE и операции над множествами"
level: middle
prompt: Как одним запросом получить по 3 последних заказа каждого клиента?
options:
  - "CROSS JOIN LATERAL с подзапросом ORDER BY created_at DESC LIMIT 3, который ссылается на c.id"
  - "JOIN orders LIMIT 3"
  - "GROUP BY customer_id LIMIT 3"
  - "UNION ALL трёх запросов"
answer: 0
explain: |
  `LIMIT` во внешнем запросе ограничил бы весь результат. LATERAL выполняет подзапрос с `LIMIT` для каждого клиента. Ещё один способ — оконная функция `row_number()`.
```

```quiz
id: test-semi-join
type: choice
part: "CASE и операции над множествами"
level: middle
prompt: Нужны клиенты, у которых есть хотя бы один заказ, без размножения строк. Что выбрать?
options:
  - "WHERE EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id)"
  - "JOIN orders o ON o.customer_id = c.id"
  - "LEFT JOIN orders o ON o.customer_id = c.id"
  - "CROSS JOIN orders"
answer: 0
explain: |
  JOIN повторит клиента для каждого заказа, и придётся добавлять `DISTINCT`. `EXISTS` (semi-join) только проверяет наличие.
```

::::
