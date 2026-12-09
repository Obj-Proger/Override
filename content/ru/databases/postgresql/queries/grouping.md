---
id: pg.queries.grouping
title: Агрегаты, GROUP BY и HAVING
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 3
requires: [pg.queries.joins]
quickCheck: [count-null, group-sum, where-having, group-column-rule]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-total
type: choice
prompt: Нужно узнать общую сумму всех заказов. Что выгоднее — выгрузить все заказы в C# и сложить там или посчитать в базе?
options:
  - "Посчитать в базе: по сети уйдёт одно число вместо миллиона строк"
  - "Выгрузить в C#: база не умеет складывать"
  - "Без разницы"
  - "Выгрузить в C#: так всегда быстрее"
answer: 0
explain: |
  База умеет сворачивать много строк в одно значение. Передавать по сети и держать в памяти все строки ради одной суммы — расточительно.
```

::::

::::part Агрегатные функции

### Много строк — одно значение

**Агрегатная функция** сворачивает множество строк в одно значение:

- `COUNT(*)` — число строк;
- `COUNT(столбец)` — число строк, где значение **не** `NULL`;
- `SUM(столбец)`, `AVG(столбец)` — сумма и среднее;
- `MIN(столбец)`, `MAX(столбец)` — наименьшее и наибольшее.

```sql
SELECT COUNT(*) AS orders, SUM(total) AS revenue, AVG(total) AS average
FROM orders;
```

Аналоги в LINQ — `Count()`, `Sum()`, `Average()`, `Min()`, `Max()`.

### Агрегаты и NULL

Все агрегаты, кроме `COUNT(*)`, **пропускают `NULL`**:

- `COUNT(phone)` считает только клиентов с телефоном;
- `AVG(age)` делит сумму известных возрастов на **их** количество, а не на число всех строк;
- если все значения `NULL` (или строк нет), `SUM` и `AVG` вернут `NULL`, а не 0. Нужен ноль — `COALESCE(SUM(total), 0)`.

### COUNT(DISTINCT …)

`COUNT(DISTINCT customer_id)` считает **различные** значения: сколько разных клиентов сделали заказы.

### Целочисленное деление

`AVG` по целым возвращает дробное число, а вот деление двух целых в SQL, как и в C#, **целочисленное**: `7 / 2 = 3`. Чтобы получить 3.5, приводят тип: `7 / 2.0` или `7::numeric / 2`.

```quiz
id: count-null
type: output
lang: sql
prompt: Что вернёт запрос? Введите два числа через пробел.
code: |
  WITH customers(name, phone) AS (
      VALUES ('Анна', '111'), ('Борис', NULL), ('Вера', '333'), ('Глеб', NULL)
  )
  SELECT COUNT(*), COUNT(phone) FROM customers;
answer: "4 2"
explain: |
  `COUNT(*)` считает все строки, `COUNT(phone)` — только строки, где телефон не `NULL`.
variants:
  - code: |
      WITH t(age) AS (VALUES (20), (NULL), (40))
      SELECT AVG(age)::int, COUNT(age) FROM t;
    answer: "30 2"
    explain: |
      `AVG` пропускает `NULL`: (20 + 40) / 2 = 30, а не (20 + 40) / 3. `COUNT(age)` тоже не считает `NULL`.
```

```quiz
id: sum-empty
type: choice
prompt: Что вернёт SELECT SUM(total) FROM orders WHERE customer_id = 999, если у клиента 999 нет заказов?
options:
  - "NULL"
  - "0"
  - "Пустой результат без строк"
  - "Ошибку"
answer: 0
explain: |
  Агрегат без `GROUP BY` всегда возвращает одну строку, а сумма пустого множества — `NULL`. Чтобы получить 0, пишут `COALESCE(SUM(total), 0)`. `COUNT(*)` в такой ситуации вернул бы 0.
variants:
  - prompt: Что вернёт SELECT COUNT(*) FROM orders WHERE customer_id = 999, если у клиента 999 нет заказов?
    options:
      - "0"
      - "NULL"
      - "Пустой результат без строк"
      - "Ошибку"
    answer: 0
    explain: |
      `COUNT` — единственный агрегат, который для пустого множества возвращает 0, а не `NULL`.
```

::::

::::part GROUP BY

### Агрегаты по группам

Чаще нужна не одна сумма на всю таблицу, а сумма **для каждого** клиента, города, месяца. `GROUP BY` делит строки на группы с одинаковым значением и считает агрегаты внутри каждой:

```sql
SELECT customer_id, COUNT(*) AS orders, SUM(total) AS spent
FROM orders
GROUP BY customer_id;
```

| customer_id | orders | spent |
|---|---|---|
| 1 | 2 | 800 |
| 2 | 1 | 900 |

Каждая группа превращается в **одну строку** результата. Аналог в LINQ — `GroupBy(o => o.CustomerId).Select(g => new { g.Key, Count = g.Count(), Spent = g.Sum(o => o.Total) })`.

Группировать можно по нескольким столбцам (`GROUP BY city, year`) и по выражениям (`GROUP BY date_trunc('month', created_at)` — по месяцам). Строки с `NULL` в столбце группировки попадают в **одну** общую группу.

### Главное правило

В `SELECT` запроса с `GROUP BY` можно писать только:

- столбцы, перечисленные в `GROUP BY`;
- агрегатные функции.

```sql
-- ошибка: name не в GROUP BY и не агрегат
SELECT customer_id, name, SUM(total)
FROM orders
GROUP BY customer_id;
```

Почему: в группе много строк, и у каждой своё значение столбца. База не знает, какое из них показать, поэтому требует либо группировать по столбцу, либо свернуть его агрегатом (`MIN(name)`, `string_agg(name, ', ')`).

Исключение PostgreSQL: если группировка идёт по **первичному ключу** таблицы, остальные столбцы этой таблицы писать можно — они однозначно определяются ключом.

### Группировка после JOIN

Типичный отчёт: имя клиента и сумма его заказов.

```sql
SELECT c.name, COUNT(o.id) AS orders, COALESCE(SUM(o.total), 0) AS spent
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
GROUP BY c.id, c.name
ORDER BY spent DESC;
```

Обратите внимание на `COUNT(o.id)`, а не `COUNT(*)`: у клиента без заказов после LEFT JOIN одна строка с `NULL`, и `COUNT(*)` посчитал бы её как один заказ. `COUNT(o.id)` пропускает `NULL` и даёт 0.

```quiz
id: group-sum
type: output
lang: sql
prompt: Что вернёт запрос? Введите сумму для Москвы.
code: |
  WITH orders(city, total) AS (
      VALUES ('Москва', 500), ('Казань', 300), ('Москва', 200), ('Сочи', 100), ('Москва', 50)
  )
  SELECT SUM(total) FROM orders GROUP BY city HAVING city = 'Москва';
answer: "750"
explain: |
  В группу «Москва» попали три заказа: 500 + 200 + 50.
variants:
  - code: |
      WITH orders(city, total) AS (
          VALUES ('Москва', 500), ('Казань', 300), ('Москва', 200), ('Сочи', 100), ('Москва', 50)
      )
      SELECT COUNT(*) FROM (SELECT city FROM orders GROUP BY city) AS g;
    answer: "3"
    prompt: Сколько групп получится? Введите число.
    explain: |
      Одна группа на каждое различное значение: Москва, Казань, Сочи.
```

```quiz
id: group-column-rule
type: find-bug
lang: sql
prompt: Запрос падает с ошибкой «column "o.status" must appear in the GROUP BY clause or be used in an aggregate function». В какой строке ошибка?
code: |
  SELECT o.customer_id, o.status, COUNT(*)
  FROM orders o
  GROUP BY o.customer_id;
answer: [1, 3]
explain: |
  У клиента много заказов с разными статусами, и база не знает, какой показать. Исправить можно в строке 3 — добавить `o.status` в `GROUP BY`, — или в строке 1: убрать столбец или свернуть его агрегатом.
```

```quiz
id: count-left
type: output
lang: sql
prompt: Что вернёт запрос для Веры, у которой нет заказов? Введите два числа через пробел.
code: |
  WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Вера')),
       orders(id, customer_id) AS (VALUES (10, 1), (11, 1))
  SELECT COUNT(*), COUNT(o.id)
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id
  WHERE c.name = 'Вера'
  GROUP BY c.id;
answer: "1 0"
explain: |
  После LEFT JOIN у Веры одна строка с `NULL` вместо заказа. `COUNT(*)` считает её, `COUNT(o.id)` пропускает `NULL`. Число заказов — это `COUNT(o.id)`.
```

::::

::::part HAVING и порядок выполнения

### Фильтр по группам

`WHERE` фильтрует **строки до группировки** и не может использовать агрегаты. Для условий на результат агрегата есть `HAVING` — он фильтрует **группы после** группировки:

```sql
SELECT customer_id, SUM(total) AS spent
FROM orders
WHERE status = 'paid'          -- строки: только оплаченные заказы
GROUP BY customer_id
HAVING SUM(total) > 1000;      -- группы: клиенты с суммой больше 1000
```

### Полный порядок выполнения

1. `FROM` и `JOIN` — собрать строки;
2. `WHERE` — отфильтровать строки;
3. `GROUP BY` — разбить на группы;
4. `HAVING` — отфильтровать группы;
5. `SELECT` — вычислить столбцы;
6. `DISTINCT`;
7. `ORDER BY`;
8. `LIMIT` / `OFFSET`.

Отсюда:

- агрегат в `WHERE` — ошибка («aggregate functions are not allowed in WHERE»);
- условие, которое не зависит от агрегатов, лучше писать в `WHERE`: строки отсеются раньше, и группировать придётся меньше;
- в `ORDER BY` можно сортировать по агрегату или его псевдониму: `ORDER BY spent DESC`.

### FILTER — условный агрегат

PostgreSQL позволяет посчитать несколько агрегатов с разными условиями за один проход:

```sql
SELECT customer_id,
       COUNT(*) AS all_orders,
       COUNT(*) FILTER (WHERE status = 'paid') AS paid_orders
FROM orders
GROUP BY customer_id;
```

В других СУБД то же пишут через `SUM(CASE WHEN status = 'paid' THEN 1 ELSE 0 END)`.

```quiz
id: where-having
type: choice
prompt: Нужны клиенты, у которых больше 5 заказов. Где писать условие COUNT(*) > 5?
options:
  - "В HAVING: условие на результат агрегата проверяется после группировки"
  - "В WHERE"
  - "В GROUP BY"
  - "В ON"
answer: 0
explain: |
  `WHERE` выполняется до группировки, когда заказы ещё не посчитаны, поэтому агрегаты в нём запрещены.
variants:
  - prompt: Нужна сумма заказов каждого клиента, но только по заказам 2026 года. Где писать условие на дату заказа?
    options:
      - "В WHERE: оно отбирает строки до группировки"
      - "В HAVING"
      - "В SELECT"
      - "В ORDER BY"
    answer: 0
    explain: |
      Условие на отдельные строки, а не на агрегат, пишут в `WHERE`. Так лишние строки не попадают в группы вовсе.
```

```quiz
id: having-out
type: output
lang: sql
prompt: Что вернёт запрос? Введите id клиентов через запятую без пробелов.
code: |
  WITH orders(customer_id, total, status) AS (
      VALUES (1, 700, 'paid'), (1, 600, 'new'), (2, 900, 'paid'),
             (2, 400, 'paid'), (3, 2000, 'new')
  )
  SELECT string_agg(customer_id::text, ',' ORDER BY customer_id)
  FROM (
      SELECT customer_id
      FROM orders
      WHERE status = 'paid'
      GROUP BY customer_id
      HAVING SUM(total) > 1000
  ) AS t;
answer: "2"
explain: |
  `WHERE` оставляет только оплаченные заказы: у клиента 1 — 700, у клиента 2 — 1300, у клиента 3 ничего. `HAVING` пропускает только группу с суммой больше 1000.
variants:
  - code: |
      WITH orders(customer_id, total, status) AS (
          VALUES (1, 700, 'paid'), (1, 600, 'new'), (2, 900, 'paid'),
                 (2, 400, 'paid'), (3, 2000, 'new')
      )
      SELECT string_agg(customer_id::text, ',' ORDER BY customer_id)
      FROM (
          SELECT customer_id
          FROM orders
          GROUP BY customer_id
          HAVING SUM(total) > 1000
      ) AS t;
    answer: "1,2,3"
    explain: |
      Без фильтра по статусу суммы такие: 1300, 1300 и 2000. Все три больше 1000.
```

:::level middle

### GROUPING SETS и ROLLUP

Отчёт «сумма по городам и общий итог» можно получить одним запросом: `GROUP BY ROLLUP (city)` добавит к строкам по городам строку с `NULL` в `city` — итог по всем. `GROUPING SETS ((city), (year), ())` считает несколько разных группировок за раз.

### Агрегаты-коллекции

`string_agg(name, ', ' ORDER BY name)` склеивает значения группы в строку, `array_agg(id)` собирает массив, `json_agg(row)` — JSON. Удобно, когда нужно вернуть клиента со списком его заказов одной строкой.

```quiz
id: rollup
type: choice
level: middle
prompt: Что добавляет GROUP BY ROLLUP (city) по сравнению с GROUP BY city?
options:
  - "Итоговую строку по всем группам, где city равен NULL"
  - "Сортировку групп по city"
  - "Удаление групп с NULL"
  - "Ничего, это синонимы"
answer: 0
explain: |
  `ROLLUP` считает агрегаты для каждой группы и дополнительно общий итог. Так отчёт с итогом получается одним запросом.
```

:::

::::

::::practice

```quiz
id: report-task
type: sql
prompt: |
  Таблицы `customers(id, name)` и `orders(id, customer_id, total)`. Для **каждого** клиента выведите имя, число заказов и общую сумму (0, если заказов нет). Отсортируйте по сумме по убыванию, при равной сумме — по имени.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text);
  CREATE TABLE orders (id int PRIMARY KEY, customer_id int REFERENCES customers(id), total numeric(10, 2));
  INSERT INTO customers VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера'), (4, 'Глеб');
  INSERT INTO orders VALUES
      (10, 1, 500), (11, 1, 300), (12, 2, 900), (13, 4, 450), (14, 4, 350);
solution: |
  SELECT c.name, COUNT(o.id), COALESCE(SUM(o.total), 0)
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id
  GROUP BY c.id, c.name
  ORDER BY 3 DESC, c.name;
ordered: true
explain: |
  LEFT JOIN сохраняет Веру без заказов. `COUNT(o.id)` даёт ей 0, а `COALESCE` превращает `NULL`-сумму в 0. У Анны и Глеба по 800 — их порядок задаёт имя. `ORDER BY 3` — сортировка по третьему столбцу результата.
variants:
  - prompt: |
      Таблицы `customers(id, name)` и `orders(id, customer_id, total)`. Выведите имена клиентов, у которых два заказа или больше, и их средний чек, округлённый до целого (`round(…)`). Отсортируйте по имени.
    solution: |
      SELECT c.name, round(AVG(o.total))
      FROM customers c
      JOIN orders o ON o.customer_id = c.id
      GROUP BY c.id, c.name
      HAVING COUNT(*) >= 2
      ORDER BY c.name;
    explain: |
      Условие на число заказов — агрегат, поэтому оно в `HAVING`. Средний чек Анны — 400, Глеба — 400.
```

```quiz
id: monthly-task
type: sql
prompt: |
  Таблица `orders(id, created_at, total, status)`. Для каждого месяца выведите первый день месяца (`date_trunc('month', created_at)::date`), число всех заказов и число оплаченных (`status = 'paid'`). Отсортируйте по месяцу.
setup: |
  CREATE TABLE orders (id int PRIMARY KEY, created_at date, total numeric(10, 2), status text);
  INSERT INTO orders VALUES
      (1, '2026-01-05', 500, 'paid'), (2, '2026-01-20', 300, 'new'),
      (3, '2026-02-02', 900, 'paid'), (4, '2026-02-14', 120, 'paid'),
      (5, '2026-02-28', 640, 'cancelled'), (6, '2026-03-01', 75, 'new');
solution: |
  SELECT date_trunc('month', created_at)::date AS month,
         COUNT(*),
         COUNT(*) FILTER (WHERE status = 'paid')
  FROM orders
  GROUP BY month
  ORDER BY month;
ordered: true
explain: |
  Группировка по выражению: все даты месяца приводятся к его первому дню. `FILTER` считает оплаченные заказы в той же группе, не разбивая её. В марте оплаченных нет — `COUNT` даёт 0.
variants:
  - prompt: |
      Таблица `orders(id, created_at, total, status)`. Выведите статусы, у которых сумма заказов больше 500, и эту сумму. Отсортируйте по сумме по убыванию.
    solution: |
      SELECT status, SUM(total)
      FROM orders
      GROUP BY status
      HAVING SUM(total) > 500
      ORDER BY 2 DESC;
    explain: |
      Группы по статусу: paid — 1520, cancelled — 640, new — 375. `HAVING` отсекает группу new.
```

::::

::::traps

- **Агрегаты пропускают `NULL`**, кроме `COUNT(*)`; `AVG` делит на число известных значений.
- **`SUM` пустого множества — `NULL`**, не 0: `COALESCE(SUM(…), 0)`.
- **В `SELECT` с `GROUP BY` — только столбцы группировки и агрегаты.**
- **`COUNT(*)` после LEFT JOIN** считает строку с `NULL` как заказ — используйте `COUNT(правая.id)`.
- **Агрегат в `WHERE` — ошибка**, условие на группы пишут в `HAVING`.
- **Условия без агрегатов — в `WHERE`**: меньше строк для группировки.
- **Деление целых целочисленное:** `7 / 2 = 3`.

::::

::::summary

```quiz
id: grouping-recall
type: recall
prompt: Как работают агрегаты, GROUP BY и HAVING?
answer: |
  **Агрегаты:** `COUNT(*)` — все строки; `COUNT(x)`, `SUM`, `AVG`, `MIN`, `MAX` пропускают NULL. Пустое множество: COUNT — 0, остальные — NULL (`COALESCE`). `COUNT(DISTINCT x)` — различные значения. Деление целых — целочисленное.
  **GROUP BY:** одна строка результата на группу; по нескольким столбцам и выражениям (`date_trunc`); NULL — одна группа. В SELECT — только столбцы группировки и агрегаты (исключение — группировка по первичному ключу).
  **После LEFT JOIN:** `COUNT(o.id)`, а не `COUNT(*)`, и `COALESCE(SUM(...), 0)`.
  **HAVING:** фильтр групп по агрегатам; WHERE — фильтр строк до группировки, агрегаты в нём запрещены.
  **Порядок:** FROM/JOIN → WHERE → GROUP BY → HAVING → SELECT → DISTINCT → ORDER BY → LIMIT.
  **FILTER:** `COUNT(*) FILTER (WHERE …)` — условный агрегат.
  **Middle:** ROLLUP и GROUPING SETS для итогов; `string_agg`, `array_agg`, `json_agg`.
```

::::

::::test

```quiz
id: test-count-star
type: choice
part: "Агрегатные функции"
prompt: Чем COUNT(*) отличается от COUNT(email)?
options:
  - "COUNT(*) считает все строки, COUNT(email) — только строки, где email не NULL"
  - "Ничем"
  - "COUNT(email) считает различные email"
  - "COUNT(*) не учитывает строки с NULL"
answer: 0
explain: |
  Агрегат по столбцу пропускает `NULL`. Различные значения считает `COUNT(DISTINCT email)`.
```

```quiz
id: test-avg-null
type: output
lang: sql
part: "Агрегатные функции"
prompt: Что вернёт запрос? Введите число.
code: |
  WITH t(score) AS (VALUES (10), (NULL), (20), (NULL), (30))
  SELECT AVG(score)::int FROM t;
answer: "20"
explain: |
  `AVG` считает только известные значения: (10 + 20 + 30) / 3 = 20. `NULL` не превращаются в нули.
variants:
  - code: |
      WITH t(score) AS (VALUES (10), (NULL), (20), (NULL), (30))
      SELECT AVG(COALESCE(score, 0))::int FROM t;
    answer: "12"
    explain: |
      `COALESCE` заменяет `NULL` нулями, и делить приходится на 5: 60 / 5 = 12.
```

```quiz
id: test-distinct-count
type: output
lang: sql
part: "Агрегатные функции"
prompt: Что вернёт запрос? Введите число.
code: |
  WITH orders(customer_id) AS (VALUES (1), (2), (1), (3), (1), (NULL))
  SELECT COUNT(DISTINCT customer_id) FROM orders;
answer: "3"
explain: |
  Различные значения: 1, 2, 3. `NULL` агрегат пропускает.
```

```quiz
id: test-int-div
type: output
lang: sql
part: "Агрегатные функции"
prompt: Что вернёт запрос? Введите два числа через пробел.
code: |
  SELECT 7 / 2, round(7 / 2.0, 1);
answer: "3 3.5"
explain: |
  Деление двух целых — целочисленное, как в C#: дробная часть отбрасывается. Если одно из чисел дробное (`2.0`), деление обычное; `round(…, 1)` оставляет один знак после точки.
```

```quiz
id: test-group-rows
type: choice
part: "GROUP BY"
prompt: Сколько строк вернёт SELECT city, COUNT(*) FROM customers GROUP BY city, если клиенты живут в 5 разных городах, а у 3 клиентов город не указан (NULL)?
options:
  - "6: пять городов и одна общая группа для NULL"
  - "5"
  - "8"
  - "Столько, сколько клиентов"
answer: 0
explain: |
  Каждое различное значение даёт группу, и все `NULL` попадают в одну общую группу.
```

```quiz
id: test-select-rule
type: choice
part: "GROUP BY"
prompt: Почему запрос SELECT city, name, COUNT(*) FROM customers GROUP BY city не выполнится?
options:
  - "name не входит в GROUP BY и не агрегирован: в группе города много имён, и неясно, какое показать"
  - "COUNT(*) нельзя использовать с GROUP BY"
  - "GROUP BY нельзя использовать с текстовыми столбцами"
  - "Не хватает ORDER BY"
answer: 0
explain: |
  Нужно либо добавить `name` в `GROUP BY`, либо свернуть его агрегатом, например `string_agg(name, ', ')`.
```

```quiz
id: test-left-count
type: choice
lang: sql
part: "GROUP BY"
prompt: Отчёт должен показывать для каждого клиента число заказов, у клиента без заказов — 0. Что писать в SELECT?
code: |
  SELECT c.name, ___
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id
  GROUP BY c.id, c.name;
options:
  - "COUNT(o.id)"
  - "COUNT(*)"
  - "SUM(o.id)"
  - "COUNT(c.id)"
answer: 0
explain: |
  У клиента без заказов после LEFT JOIN одна строка с `NULL` в столбцах заказа. `COUNT(*)` и `COUNT(c.id)` посчитают её как 1, а `COUNT(o.id)` пропустит `NULL` и даст 0.
```

```quiz
id: test-where-agg
type: find-bug
lang: sql
part: "HAVING и порядок выполнения"
prompt: Запрос падает с ошибкой «aggregate functions are not allowed in WHERE». В какой строке ошибка?
code: |
  SELECT customer_id, SUM(total)
  FROM orders
  WHERE SUM(total) > 1000
  GROUP BY customer_id;
answer: 3
explain: |
  `WHERE` выполняется до группировки, сумм там ещё нет. Условие переносят в `HAVING SUM(total) > 1000` после `GROUP BY`.
```

```quiz
id: test-exec-order-group
type: parsons
part: "HAVING и порядок выполнения"
prompt: Расположите этапы выполнения запроса с группировкой в порядке, в котором их выполняет база.
lines:
  - "FROM и JOIN"
  - "WHERE"
  - "GROUP BY"
  - "HAVING"
  - "SELECT"
  - "ORDER BY"
explain: |
  Строки собираются и фильтруются, затем группируются, группы фильтруются, вычисляются столбцы, результат сортируется.
```

```quiz
id: test-filter
type: output
lang: sql
part: "HAVING и порядок выполнения"
prompt: Что вернёт запрос? Введите два числа через пробел.
code: |
  WITH orders(status) AS (VALUES ('paid'), ('new'), ('paid'), ('cancelled'), ('paid'))
  SELECT COUNT(*), COUNT(*) FILTER (WHERE status = 'paid') FROM orders;
answer: "5 3"
explain: |
  `COUNT(*)` считает все заказы, а `FILTER` — только строки, удовлетворяющие условию.
variants:
  - code: |
      WITH orders(status, total) AS (VALUES ('paid', 100), ('new', 50), ('paid', 300))
      SELECT SUM(total), SUM(total) FILTER (WHERE status = 'new') FROM orders;
    answer: "450 50"
    explain: |
      Общая сумма — 450, сумма только новых заказов — 50.
```

```quiz
id: test-where-better
type: choice
part: "HAVING и порядок выполнения"
prompt: "Условие city = 'Москва' можно написать и в WHERE, и в HAVING запроса с GROUP BY city. Где лучше?"
options:
  - "В WHERE: лишние строки отсеются до группировки, и работы будет меньше"
  - "В HAVING: оно всегда быстрее"
  - "Разницы нет никакой"
  - "Только в HAVING: в WHERE условие на столбец группировки запрещено"
answer: 0
explain: |
  `HAVING` проверяет уже собранные группы. Условие, не зависящее от агрегатов, выгоднее применить раньше.
```

```quiz
id: test-rollup
type: choice
part: "HAVING и порядок выполнения"
level: middle
prompt: Как одним запросом получить суммы по городам и общий итог?
options:
  - "GROUP BY ROLLUP (city)"
  - "GROUP BY city, SUM(total)"
  - "GROUP BY city HAVING TOTAL"
  - "Только двумя разными запросами"
answer: 0
explain: |
  `ROLLUP` добавляет строку итога, в которой столбец группировки равен `NULL`.
```

```quiz
id: test-string-agg
type: output
lang: sql
part: "HAVING и порядок выполнения"
level: middle
prompt: Что вернёт запрос? Введите результат как есть.
code: |
  WITH t(city, name) AS (VALUES ('Москва', 'Вера'), ('Москва', 'Анна'), ('Сочи', 'Глеб'))
  SELECT string_agg(name, '+' ORDER BY name) FROM t WHERE city = 'Москва';
answer: "Анна+Вера"
explain: |
  `string_agg` склеивает значения группы через разделитель в заданном порядке.
```

::::
