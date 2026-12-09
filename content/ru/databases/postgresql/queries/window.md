---
id: pg.queries.window
title: Оконные функции
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 5
requires: [pg.queries.subqueries]
quickCheck: [window-keeps-rows, rank-ties, top-n, running-total]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-share
type: choice
prompt: Нужно вывести каждый заказ и рядом — общую сумму заказов этого клиента. Чем мешает GROUP BY customer_id?
options:
  - "GROUP BY сворачивает заказы клиента в одну строку, и отдельные заказы пропадают"
  - "GROUP BY нельзя использовать с SUM"
  - "Ничем не мешает"
  - "GROUP BY сортирует строки"
answer: 0
explain: |
  Нужны одновременно и детали (каждый заказ), и агрегат по группе. Для этого есть оконные функции: они считают агрегат, не сворачивая строки.
```

::::

::::part Окно и PARTITION BY

### Агрегат без сворачивания строк

**Оконная функция** считает значение по набору строк, связанных с текущей, — по **окну**, — но, в отличие от `GROUP BY`, **не сворачивает** строки: каждая строка остаётся в результате и получает своё значение.

```sql
SELECT id, customer_id, total,
       SUM(total) OVER (PARTITION BY customer_id) AS customer_total
FROM orders;
```

| id | customer_id | total | customer_total |
|---|---|---|---|
| 10 | 1 | 500 | 800 |
| 11 | 1 | 300 | 800 |
| 12 | 2 | 900 | 900 |

- `OVER (…)` превращает обычный агрегат в оконный;
- `PARTITION BY customer_id` делит строки на **разделы** — как группы в `GROUP BY`, только без сворачивания;
- пустое `OVER ()` — окно из всех строк результата.

Теперь легко посчитать долю заказа в покупках клиента: `total / SUM(total) OVER (PARTITION BY customer_id)`.

### Где можно использовать

Оконные функции вычисляются **после** `WHERE`, `GROUP BY` и `HAVING`, прямо перед `ORDER BY`. Поэтому:

- они видят уже отфильтрованные строки;
- их **нельзя** писать в `WHERE` — чтобы отфильтровать по результату окна, запрос оборачивают в подзапрос или CTE и фильтруют снаружи.

```quiz
id: window-keeps-rows
type: output
lang: sql
prompt: Что вернёт запрос? Введите два числа через пробел.
code: |
  WITH orders(id, customer_id, total) AS (
      VALUES (10, 1, 500), (11, 1, 300), (12, 2, 900), (13, 2, 100), (14, 2, 50)
  )
  SELECT COUNT(*), MAX(customer_total)
  FROM (
      SELECT id, SUM(total) OVER (PARTITION BY customer_id) AS customer_total
      FROM orders
  ) t;
answer: "5 1050"
explain: |
  Оконная функция не сворачивает строки: их по-прежнему 5. У клиента 2 сумма 900 + 100 + 50 = 1050, и это значение стоит в каждой из его трёх строк.
variants:
  - code: |
      WITH orders(id, customer_id, total) AS (
          VALUES (10, 1, 500), (11, 1, 300), (12, 2, 900), (13, 2, 100), (14, 2, 50)
      )
      SELECT COUNT(*), MAX(customer_total)
      FROM (
          SELECT customer_id, SUM(total) AS customer_total
          FROM orders
          GROUP BY customer_id
      ) t;
    answer: "2 1050"
    explain: |
      `GROUP BY` сворачивает заказы: остаётся по строке на клиента — 2 строки.
```

```quiz
id: window-in-where
type: find-bug
lang: sql
prompt: Запрос падает с ошибкой «window functions are not allowed in WHERE». В какой строке ошибка?
code: |
  SELECT id, total
  FROM orders
  WHERE total > AVG(total) OVER (PARTITION BY customer_id);
answer: 3
explain: |
  Оконные функции вычисляются после `WHERE`. Окно считают в подзапросе или CTE (`AVG(total) OVER (…) AS avg_total`), а фильтруют снаружи: `WHERE total > avg_total`.
```

::::

::::part Ранжирование

### Номер строки в разделе

Для ранжирования окну нужен **порядок** — `ORDER BY` внутри `OVER`:

```sql
SELECT customer_id, id, created_at,
       ROW_NUMBER() OVER (PARTITION BY customer_id ORDER BY created_at DESC) AS rn
FROM orders;
```

`ROW_NUMBER()` нумерует строки каждого раздела с 1 в заданном порядке. Самый свежий заказ клиента получает `rn = 1`.

### Три функции ранга

Они отличаются только поведением при **равных** значениях. Для очков 100, 90, 90, 80:

| очки | ROW_NUMBER | RANK | DENSE_RANK |
|---|---|---|---|
| 100 | 1 | 1 | 1 |
| 90 | 2 | 2 | 2 |
| 90 | 3 | 2 | 2 |
| 80 | 4 | 4 | 3 |

- `ROW_NUMBER` — всегда разные номера; кто из равных первый — не определено (добавьте второй ключ сортировки);
- `RANK` — равные получают одинаковый ранг, следующий ранг **пропускается** (как места в спорте: два вторых, затем четвёртый);
- `DENSE_RANK` — одинаковый ранг без пропусков.

### Top-N в каждой группе

Классическая задача собеседования: «последний заказ каждого клиента» или «три самых дорогих товара в каждой категории». Решение — пронумеровать строки внутри раздела и отфильтровать снаружи:

```sql
WITH ranked AS (
    SELECT title, category, price,
           ROW_NUMBER() OVER (PARTITION BY category ORDER BY price DESC) AS rn
    FROM products
)
SELECT title, category, price
FROM ranked
WHERE rn <= 3;
```

Если товары с равной ценой должны попасть в топ вместе, вместо `ROW_NUMBER` берут `RANK` или `DENSE_RANK`.

```quiz
id: rank-ties
type: output
lang: sql
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(name, score) AS (VALUES ('А', 100), ('Б', 90), ('В', 90), ('Г', 80))
  SELECT string_agg(r::text, ',' ORDER BY score DESC, name)
  FROM (SELECT name, score, RANK() OVER (ORDER BY score DESC) AS r FROM t) x;
answer: "1,2,2,4"
explain: |
  `RANK` даёт равным одинаковый ранг и пропускает следующий: после двух вторых мест идёт четвёртое.
variants:
  - code: |
      WITH t(name, score) AS (VALUES ('А', 100), ('Б', 90), ('В', 90), ('Г', 80))
      SELECT string_agg(r::text, ',' ORDER BY score DESC, name)
      FROM (SELECT name, score, DENSE_RANK() OVER (ORDER BY score DESC) AS r FROM t) x;
    answer: "1,2,2,3"
    explain: |
      `DENSE_RANK` даёт равным одинаковый ранг, но не пропускает номера: после двух вторых идёт третий.
```

```quiz
id: top-n
type: choice
prompt: Как вывести самый дорогой товар в каждой категории вместе с его названием?
options:
  - "Пронумеровать ROW_NUMBER() OVER (PARTITION BY category ORDER BY price DESC) в подзапросе и оставить rn = 1"
  - "SELECT category, title, MAX(price) FROM products GROUP BY category"
  - "SELECT title, MAX(price) OVER () FROM products"
  - "SELECT title FROM products ORDER BY price DESC LIMIT 1"
answer: 0
explain: |
  `GROUP BY category` не позволит вывести `title` без агрегата. `LIMIT 1` вернёт один товар на всю таблицу, а `MAX(…) OVER ()` — общий максимум в каждой строке.
variants:
  - prompt: Как вывести последний (по created_at) заказ каждого клиента?
    options:
      - "ROW_NUMBER() OVER (PARTITION BY customer_id ORDER BY created_at DESC) в подзапросе и фильтр rn = 1 снаружи"
      - "SELECT * FROM orders ORDER BY created_at DESC LIMIT 1"
      - "SELECT customer_id, MAX(created_at), id FROM orders GROUP BY customer_id"
      - "WHERE ROW_NUMBER() OVER (ORDER BY created_at) = 1"
    answer: 0
    explain: |
      Нумерация внутри раздела клиента и фильтр снаружи. Оконную функцию нельзя писать в `WHERE`, а `id` без агрегата в `GROUP BY` не допускается.
```

::::

::::part Порядок в окне

### Накопительный итог

Если у агрегата в окне есть `ORDER BY`, окно становится **нарастающим**: от начала раздела до текущей строки.

```sql
SELECT created_at, total,
       SUM(total) OVER (ORDER BY created_at) AS running_total
FROM orders;
```

| created_at | total | running_total |
|---|---|---|
| 01.01 | 500 | 500 |
| 02.01 | 300 | 800 |
| 05.01 | 900 | 1700 |

Так строят графики роста выручки, баланс счёта после каждой операции.

Тонкость: по умолчанию окно с `ORDER BY` включает все строки с **таким же** значением сортировки (рамка `RANGE`). Если две строки имеют одну дату, они получат одинаковый итог. Чтобы накапливать строго по строкам, указывают рамку явно: `ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW`, или делают порядок однозначным (`ORDER BY created_at, id`).

### Скользящее окно

Рамку можно ограничить: `AVG(total) OVER (ORDER BY day ROWS BETWEEN 6 PRECEDING AND CURRENT ROW)` — среднее за последние 7 строк (скользящее среднее за неделю, если строка — день).

### LAG и LEAD

`LAG(столбец)` возвращает значение из **предыдущей** строки окна, `LEAD(столбец)` — из **следующей**. Без пары (первая или последняя строка) — `NULL`, либо значение по умолчанию: `LAG(total, 1, 0)`.

```sql
SELECT day, revenue,
       revenue - LAG(revenue) OVER (ORDER BY day) AS change
FROM daily_revenue;
```

Так считают изменение к прошлому дню, время между событиями пользователя, находят пропуски в последовательности.

### FIRST_VALUE и именованные окна

`FIRST_VALUE(x) OVER (…)` — значение из первой строки окна. Если одно окно нужно нескольким функциям, его называют один раз: `… OVER w … WINDOW w AS (PARTITION BY customer_id ORDER BY created_at)`.

```quiz
id: running-total
type: output
lang: sql
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(day, amount) AS (VALUES (1, 100), (2, 50), (3, 200), (4, 25))
  SELECT string_agg(s::text, ',' ORDER BY day)
  FROM (SELECT day, SUM(amount) OVER (ORDER BY day) AS s FROM t) x;
answer: "100,150,350,375"
explain: |
  С `ORDER BY` окно растёт от начала до текущей строки: каждая сумма — накопленный итог.
variants:
  - code: |
      WITH t(day, amount) AS (VALUES (1, 100), (2, 50), (3, 200), (4, 25))
      SELECT string_agg(COALESCE(d::text, 'null'), ',' ORDER BY day)
      FROM (SELECT day, amount - LAG(amount) OVER (ORDER BY day) AS d FROM t) x;
    answer: "null,-50,150,-175"
    explain: |
      `LAG` берёт значение предыдущей строки. У первой строки предыдущей нет, поэтому разность — `NULL`.
```

```quiz
id: range-ties
type: output
lang: sql
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(id, day, amount) AS (VALUES (1, 1, 100), (2, 2, 50), (3, 2, 30), (4, 3, 10))
  SELECT string_agg(s::text, ',' ORDER BY id)
  FROM (SELECT id, SUM(amount) OVER (ORDER BY day) AS s FROM t) x;
answer: "100,180,180,190"
explain: |
  У строк 2 и 3 одинаковый день. Рамка по умолчанию (`RANGE`) включает все строки с тем же значением сортировки, поэтому обе получают итог 180, а не 150 и 180.
variants:
  - code: |
      WITH t(id, day, amount) AS (VALUES (1, 1, 100), (2, 2, 50), (3, 2, 30), (4, 3, 10))
      SELECT string_agg(s::text, ',' ORDER BY id)
      FROM (SELECT id, SUM(amount) OVER (ORDER BY day, id) AS s FROM t) x;
    answer: "100,150,180,190"
    explain: |
      Второй ключ `id` делает порядок однозначным: равных значений сортировки нет, итог накапливается строго по строкам.
```

:::level middle

### Рамки ROWS, RANGE и GROUPS

Рамка задаёт, какие строки раздела входят в окно текущей строки:

- `ROWS` — по количеству строк (`2 PRECEDING` — две строки назад);
- `RANGE` — по значению сортировки (`INTERVAL '7 days' PRECEDING` — за неделю до текущей даты, сколько бы строк там ни было);
- `GROUPS` — по группам равных значений.

Рамка по умолчанию с `ORDER BY` — `RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW`; без `ORDER BY` — весь раздел. Отсюда частая ошибка с `LAST_VALUE`: без явной рамки «последней» оказывается текущая строка. Нужна рамка до `UNBOUNDED FOLLOWING`.

```quiz
id: last-value
type: choice
level: middle
prompt: Почему LAST_VALUE(price) OVER (ORDER BY price) возвращает цену текущей строки, а не максимальную?
options:
  - "Рамка по умолчанию заканчивается на текущей строке, и она же последняя в окне"
  - "LAST_VALUE работает только с датами"
  - "LAST_VALUE возвращает первую строку раздела"
  - "Это ошибка PostgreSQL"
answer: 0
explain: |
  Нужна рамка `ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING` или `FIRST_VALUE` с обратной сортировкой.
```

:::

::::

::::practice

```quiz
id: top-task
type: sql
prompt: |
  Таблица `products(id, title, category, price)`. Выведите по **два** самых дорогих товара в каждой категории: категорию, название и цену. При равной цене первым идёт товар с меньшим `id`. Отсортируйте по категории, затем по цене по убыванию.
setup: |
  CREATE TABLE products (id int PRIMARY KEY, title text, category text, price numeric(10, 2));
  INSERT INTO products VALUES
      (1, 'Чайник', 'кухня', 2500), (2, 'Кружка', 'кухня', 450), (3, 'Тостер', 'кухня', 3200),
      (4, 'Лампа', 'свет', 1200), (5, 'Торшер', 'свет', 5400), (6, 'Ночник', 'свет', 1200),
      (7, 'Блендер', 'кухня', 2500);
solution: |
  WITH ranked AS (
      SELECT category, title, price,
             ROW_NUMBER() OVER (PARTITION BY category ORDER BY price DESC, id) AS rn
      FROM products
  )
  SELECT category, title, price
  FROM ranked
  WHERE rn <= 2
  ORDER BY category, price DESC;
ordered: true
explain: |
  Нумерация внутри каждой категории, фильтр снаружи — оконную функцию нельзя писать в `WHERE`. Чайник и Блендер стоят одинаково, второй ключ `id` выбирает Чайник; так же Лампа обходит Ночник.
variants:
  - prompt: |
      Таблица `products(id, title, category, price)`. Для каждого товара выведите название, цену и среднюю цену его категории, округлённую до целого (`round(…)`). Отсортируйте по `id`.
    solution: |
      SELECT title, price, round(AVG(price) OVER (PARTITION BY category))
      FROM products
      ORDER BY id;
    explain: |
      Окно по категории считает среднее, не сворачивая строки: у каждого товара своя строка и среднее его категории.
```

```quiz
id: running-task
type: sql
prompt: |
  Таблица `payments(id, paid_at, amount)`. Выведите для каждого платежа дату, сумму и накопленный итог по всем платежам к этому моменту. Порядок — по дате, при одинаковой дате — по `id`; итог накапливается строго построчно.
setup: |
  CREATE TABLE payments (id int PRIMARY KEY, paid_at date, amount numeric(10, 2));
  INSERT INTO payments VALUES
      (1, '2026-03-01', 1000), (2, '2026-03-02', 250), (3, '2026-03-02', 400),
      (4, '2026-03-05', 150), (5, '2026-03-07', 800);
solution: |
  SELECT paid_at, amount,
         SUM(amount) OVER (ORDER BY paid_at, id) AS running_total
  FROM payments
  ORDER BY paid_at, id;
ordered: true
explain: |
  Второй ключ сортировки `id` делает порядок однозначным, и платежи за 2 марта получают разные итоги: 1250 и 1650. С одним `ORDER BY paid_at` у них был бы одинаковый итог 1650.
variants:
  - prompt: |
      Таблица `payments(id, paid_at, amount)`. Выведите для каждого платежа дату, сумму и разницу с предыдущим платежом (по дате, затем по `id`). У первого платежа разница должна быть `NULL`.
    solution: |
      SELECT paid_at, amount,
             amount - LAG(amount) OVER (ORDER BY paid_at, id)
      FROM payments
      ORDER BY paid_at, id;
    explain: |
      `LAG` берёт сумму предыдущей строки окна. У первой строки предыдущей нет, и разность получается `NULL`.
```

::::

::::traps

- **Оконная функция не сворачивает строки** — в отличие от `GROUP BY`.
- **Оконные функции нельзя использовать в `WHERE`** — фильтруют в подзапросе или CTE.
- **`ROW_NUMBER`, `RANK`, `DENSE_RANK`** различаются на равных значениях: разные номера, ранги с пропуском, без пропуска.
- **Неоднозначный порядок в окне** даёт непредсказуемую нумерацию — добавляйте второй ключ.
- **`ORDER BY` в окне делает его нарастающим**, а рамка `RANGE` по умолчанию объединяет строки с равным ключом.
- **`LAG`/`LEAD` на краях дают `NULL`** — или значение по умолчанию.
- **`LAST_VALUE` без явной рамки** возвращает текущую строку.

::::

::::summary

```quiz
id: window-recall
type: recall
prompt: Что такое оконные функции и какие задачи они решают?
answer: |
  **Суть:** `функция OVER (PARTITION BY … ORDER BY … рамка)` считает значение по окну строк, не сворачивая их. `PARTITION BY` — разделы, как группы; `OVER ()` — все строки. Вычисляются после WHERE/GROUP BY/HAVING, поэтому в WHERE их нельзя — фильтр в подзапросе или CTE.
  **Ранжирование:** `ROW_NUMBER` (всегда разные), `RANK` (равные — одинаковый ранг, следующий пропускается), `DENSE_RANK` (без пропусков). Top-N в группе: нумерация в CTE + `WHERE rn <= N`.
  **Нарастающие окна:** агрегат с `ORDER BY` — накопительный итог; рамка по умолчанию `RANGE` объединяет равные ключи, для построчного — второй ключ или `ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW`. Скользящее среднее — `ROWS BETWEEN 6 PRECEDING AND CURRENT ROW`.
  **Соседи:** `LAG`/`LEAD` — предыдущая/следующая строка (на краях NULL или значение по умолчанию); `FIRST_VALUE`; `WINDOW w AS (…)`.
  **Middle:** рамки ROWS/RANGE/GROUPS; `LAST_VALUE` без рамки до `UNBOUNDED FOLLOWING` возвращает текущую строку.
```

::::

::::test

```quiz
id: test-window-vs-group
type: choice
part: "Окно и PARTITION BY"
prompt: Чем SUM(total) OVER (PARTITION BY customer_id) отличается от SUM(total) … GROUP BY customer_id?
options:
  - "Оконная функция оставляет каждую строку и добавляет к ней сумму по клиенту, GROUP BY сворачивает строки клиента в одну"
  - "Ничем"
  - "Оконная функция считает сумму по всей таблице"
  - "GROUP BY не умеет считать суммы"
answer: 0
explain: |
  Окно даёт и детали, и агрегат в одной строке. Поэтому с ним легко посчитать долю заказа в покупках клиента.
```

```quiz
id: test-over-empty
type: output
lang: sql
part: "Окно и PARTITION BY"
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(x) AS (VALUES (10), (20), (70))
  SELECT string_agg(p::text, ',' ORDER BY x)
  FROM (SELECT x, x * 100 / SUM(x) OVER () AS p FROM t) s;
answer: "10,20,70"
explain: |
  `OVER ()` — окно из всех строк: сумма 100 стоит в каждой строке. Каждое значение делится на неё — получаются доли в процентах.
```

```quiz
id: test-window-where
type: choice
part: "Окно и PARTITION BY"
prompt: Как оставить только заказы, сумма которых больше средней суммы заказов клиента?
options:
  - "Посчитать AVG(total) OVER (PARTITION BY customer_id) в подзапросе или CTE и отфильтровать снаружи"
  - "WHERE total > AVG(total) OVER (PARTITION BY customer_id)"
  - "HAVING total > AVG(total)"
  - "GROUP BY customer_id, total"
answer: 0
explain: |
  Оконные функции вычисляются после `WHERE` и `HAVING`, поэтому фильтровать по ним можно только во внешнем запросе.
```

```quiz
id: test-row-number
type: output
lang: sql
part: "Ранжирование"
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(customer, day) AS (VALUES ('А', 3), ('Б', 1), ('А', 1), ('А', 2), ('Б', 5))
  SELECT string_agg(customer || rn, ',' ORDER BY customer, day)
  FROM (SELECT customer, day,
               ROW_NUMBER() OVER (PARTITION BY customer ORDER BY day DESC) AS rn
        FROM t) x;
answer: "А3,А2,А1,Б2,Б1"
explain: |
  Нумерация идёт внутри каждого покупателя заново, по убыванию дня: у А день 3 — номер 1, день 1 — номер 3. Результат склеен по возрастанию дня.
```

```quiz
id: test-rank-kind
type: choice
part: "Ранжирование"
prompt: Какая функция присвоит результатам 100, 90, 90, 80 ранги 1, 2, 2, 3?
options:
  - "DENSE_RANK()"
  - "RANK()"
  - "ROW_NUMBER()"
  - "NTILE(3)"
answer: 0
explain: |
  `RANK` дал бы 1, 2, 2, 4 (с пропуском), `ROW_NUMBER` — 1, 2, 3, 4.
variants:
  - prompt: Какая функция присвоит результатам 100, 90, 90, 80 ранги 1, 2, 2, 4?
    options:
      - "RANK()"
      - "DENSE_RANK()"
      - "ROW_NUMBER()"
      - "COUNT(*)"
    answer: 0
    explain: |
      `RANK` — как места в спорте: после двух вторых мест следующее — четвёртое.
```

```quiz
id: test-top-n-bug
type: find-bug
lang: sql
part: "Ранжирование"
prompt: Запрос должен вернуть самый свежий заказ каждого клиента, но возвращает один заказ на всю таблицу. В какой строке ошибка?
code: |
  WITH ranked AS (
      SELECT id, customer_id,
             ROW_NUMBER() OVER (ORDER BY created_at DESC) AS rn
      FROM orders
  )
  SELECT id, customer_id FROM ranked WHERE rn = 1;
answer: 3
explain: |
  Без `PARTITION BY customer_id` нумерация сквозная по всей таблице, и `rn = 1` только у одной строки. Нужно `OVER (PARTITION BY customer_id ORDER BY created_at DESC)`.
```

```quiz
id: test-ties-order
type: choice
part: "Ранжирование"
prompt: Почему ROW_NUMBER() OVER (ORDER BY price) может давать разную нумерацию при повторных запусках?
options:
  - "У строк с одинаковой ценой порядок не определён; нужен второй ключ сортировки, например id"
  - "ROW_NUMBER нумерует случайно"
  - "ROW_NUMBER зависит от текущего времени"
  - "Нумерация всегда одинаковая"
answer: 0
explain: |
  База может отдать равные строки в любом порядке. Однозначная сортировка (`ORDER BY price, id`) даёт стабильный результат.
```

```quiz
id: test-running
type: output
lang: sql
part: "Порядок в окне"
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(n, v) AS (VALUES (1, 5), (2, 5), (3, 10))
  SELECT string_agg(s::text, ',' ORDER BY n)
  FROM (SELECT n, SUM(v) OVER (ORDER BY n) AS s FROM t) x;
answer: "5,10,20"
explain: |
  Нарастающее окно: 5, 5 + 5, 5 + 5 + 10.
variants:
  - code: |
      WITH t(n, v) AS (VALUES (1, 5), (2, 5), (3, 10))
      SELECT string_agg(s::text, ',' ORDER BY n)
      FROM (SELECT n, SUM(v) OVER () AS s FROM t) x;
    answer: "20,20,20"
    explain: |
      Без `ORDER BY` окно — все строки, и у каждой одна и та же общая сумма.
```

```quiz
id: test-lead
type: output
lang: sql
part: "Порядок в окне"
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(n, v) AS (VALUES (1, 10), (2, 30), (3, 60))
  SELECT string_agg(COALESCE(nx::text, 'null'), ',' ORDER BY n)
  FROM (SELECT n, LEAD(v) OVER (ORDER BY n) AS nx FROM t) x;
answer: "30,60,null"
explain: |
  `LEAD` берёт значение следующей строки. У последней строки следующей нет — `NULL`.
```

```quiz
id: test-moving
type: choice
part: "Порядок в окне"
prompt: Как посчитать скользящее среднее выручки за последние 7 дней, если в таблице по одной строке на день?
options:
  - "AVG(revenue) OVER (ORDER BY day ROWS BETWEEN 6 PRECEDING AND CURRENT ROW)"
  - "AVG(revenue) OVER (PARTITION BY day)"
  - "AVG(revenue) GROUP BY day LIMIT 7"
  - "AVG(revenue) OVER (ORDER BY day ROWS 7 FOLLOWING)"
answer: 0
explain: |
  Рамка из шести предыдущих строк и текущей — ровно 7 дней. `PARTITION BY day` дал бы окно из одной строки.
```

```quiz
id: test-frames
type: choice
part: "Порядок в окне"
level: middle
prompt: Чем рамка ROWS отличается от RANGE?
options:
  - "ROWS отсчитывает строки, RANGE — значения ключа сортировки, поэтому строки с равным ключом попадают в окно вместе"
  - "ROWS работает только с числами, RANGE — с датами"
  - "Ничем"
  - "RANGE считает строки в обратном порядке"
answer: 0
explain: |
  С `RANGE` все строки с одинаковой датой входят в окно разом. С `ROWS` окно растёт строго по одной строке.
```

```quiz
id: test-last-value
type: choice
part: "Порядок в окне"
level: middle
prompt: Как получить в каждой строке самую большую цену категории через LAST_VALUE(price) OVER (PARTITION BY category ORDER BY price)?
options:
  - "Добавить рамку ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING"
  - "Убрать PARTITION BY"
  - "Заменить ORDER BY price на ORDER BY price DESC"
  - "Ничего не менять, это уже работает"
answer: 0
explain: |
  Рамка по умолчанию заканчивается на текущей строке, поэтому без неё `LAST_VALUE` возвращает текущую цену. Проще ещё — `MAX(price) OVER (PARTITION BY category)`.
```

::::
