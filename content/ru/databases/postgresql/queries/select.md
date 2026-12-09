---
id: pg.queries.select
title: SELECT, WHERE и ORDER BY
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 1
requires: []
quickCheck: [null-compare, where-and-or, order-limit, like-pattern]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-table
type: choice
prompt: Чем таблица в реляционной базе данных похожа на List<T> в C#?
options:
  - "Строки таблицы — как объекты одного типа, а столбцы — как их свойства"
  - "Таблица хранит только числа"
  - "Таблица, как List<T>, всегда упорядочена по порядку добавления"
  - "Ничем: таблица — это файл на диске"
answer: 0
explain: |
  Таблица описывает однотипные записи: у каждой строки одинаковый набор столбцов. Но в отличие от `List<T>`, порядок строк в таблице не гарантирован — его задают в запросе.
```

::::

::::part Таблицы и первый запрос

### Зачем база данных

Данные приложения — пользователи, заказы, товары — нужно хранить надёжно, искать быстро и менять одновременно из многих запросов. В памяти программы они пропадут при перезапуске, а в файлах их неудобно искать и легко испортить. Эти задачи решает **СУБД** — система управления базами данных. PostgreSQL — одна из самых популярных СУБД, бесплатная и открытая.

### Таблицы, строки, столбцы

**Реляционная** база хранит данные в **таблицах**. У таблицы фиксированный набор **столбцов** (у каждого имя и тип), а данные — это **строки**. Пример — таблица клиентов магазина `customers`:

| id | name | city | age |
|---|---|---|---|
| 1 | Анна | Москва | 31 |
| 2 | Борис | Казань | 45 |
| 3 | Вера | Москва | NULL |

Аналогия с C#: таблица — `List<Customer>`, строка — объект `Customer`, столбец — свойство. `NULL` — «значение неизвестно», как `null` у `int?`.

### SQL

С базой разговаривают на языке **SQL** (Structured Query Language). Он **декларативный**: вы описываете, **что** хотите получить, а не **как** это найти. Как именно искать — решает сама СУБД. Это похоже на LINQ: `customers.Where(c => c.City == "Москва").Select(c => c.Name)`.

### SELECT и FROM

Самый частый запрос — выборка:

```sql
SELECT name, city    -- какие столбцы вернуть
FROM customers;      -- из какой таблицы
```

- `SELECT` перечисляет столбцы результата. `SELECT *` — все столбцы (удобно для просмотра, но в коде приложения столбцы лучше называть явно: таблица может измениться).
- `FROM` называет таблицу.
- Точка с запятой завершает запрос.

В `SELECT` можно вычислять выражения и давать им имена через `AS`:

```sql
SELECT name, age + 1 AS next_age
FROM customers;
```

Ключевые слова SQL не чувствительны к регистру (`select` = `SELECT`), их принято писать заглавными. А вот строки в одинарных кавычках — `'Москва'` — сравниваются с учётом регистра. Двойные кавычки в PostgreSQL означают не строку, а **имя** (столбца или таблицы).

### DISTINCT

`SELECT DISTINCT city FROM customers` убирает повторяющиеся строки результата: каждый город появится один раз. Как `Distinct()` в LINQ.

```quiz
id: distinct-count
type: output
lang: sql
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH customers(name, city) AS (
      VALUES ('Анна', 'Москва'), ('Борис', 'Казань'),
             ('Вера', 'Москва'), ('Глеб', 'Казань'), ('Дина', 'Сочи')
  )
  SELECT COUNT(*) FROM (SELECT DISTINCT city FROM customers) AS t;
answer: "3"
explain: |
  `DISTINCT` оставляет по одной строке на каждое значение: Москва, Казань, Сочи. `WITH … AS (VALUES …)` здесь просто задаёт маленькую таблицу прямо в запросе.
variants:
  - code: |
      WITH customers(name, city) AS (
          VALUES ('Анна', 'Москва'), ('Борис', 'москва'), ('Вера', 'Москва')
      )
      SELECT COUNT(*) FROM (SELECT DISTINCT city FROM customers) AS t;
    explain: |
      Строки сравниваются с учётом регистра: 'Москва' и 'москва' — разные значения. Различных городов два.
    answer: "2"
```

```quiz
id: quotes
type: choice
prompt: "Чем в PostgreSQL отличаются 'name' и \"name\"?"
options:
  - "'name' — строковое значение, \"name\" — имя столбца или таблицы"
  - "Ничем, это синонимы"
  - "\"name\" — строка, 'name' — имя столбца"
  - "Одинарные кавычки запрещены"
answer: 0
explain: |
  Строки пишут в одинарных кавычках. Двойные кавычки берут идентификатор как есть — например, имя с заглавными буквами или пробелом.
```

::::

::::part Фильтрация WHERE

### Условие для строк

`WHERE` оставляет только строки, для которых условие истинно, — как `Where` в LINQ:

```sql
SELECT name, age
FROM customers
WHERE city = 'Москва' AND age >= 30;
```

Операторы сравнения: `=`, `<>` (или `!=`), `<`, `<=`, `>`, `>=`. Обратите внимание: равенство в SQL — **один** знак `=`, не `==`.

Логика: `AND`, `OR`, `NOT`. `AND` выполняется раньше `OR`, поэтому в смешанных условиях ставьте скобки:

```sql
-- клиенты из Москвы или Казани старше 40
WHERE (city = 'Москва' OR city = 'Казань') AND age > 40
```

Без скобок условие прочиталось бы как «москвичи любого возраста или казанцы старше 40».

### Удобные операторы

- `age BETWEEN 18 AND 30` — от 18 до 30 **включительно**;
- `city IN ('Москва', 'Казань')` — одно из значений списка;
- `name LIKE 'А%'` — сравнение с шаблоном: `%` — любое число любых символов, `_` — ровно один символ. `ILIKE` — то же без учёта регистра (особенность PostgreSQL).

### NULL — не значение, а «неизвестно»

`NULL` означает, что значение неизвестно или отсутствует. С ним SQL ведёт себя непривычно: **любое сравнение с NULL даёт не true и не false, а NULL** («неизвестно»). Логика становится трёхзначной.

```sql
SELECT name FROM customers WHERE age = NULL;    -- всегда пусто!
SELECT name FROM customers WHERE age IS NULL;   -- правильно
```

`age = NULL` — это «равен ли неизвестный возраст неизвестному значению?». Ответ — «неизвестно», а `WHERE` оставляет только строки, где условие **истинно**. Поэтому для проверки на `NULL` есть специальные операторы `IS NULL` и `IS NOT NULL`.

Ещё ловушки:

- `WHERE age <> 30` **не вернёт** строки, где `age` равен `NULL`: сравнение снова «неизвестно».
- `NOT IN` со списком, где есть `NULL`, не вернёт ничего: `x NOT IN (1, NULL)` — это `x <> 1 AND x <> NULL`, а второе всегда «неизвестно».
- `COALESCE(age, 0)` подставляет значение вместо `NULL`, как `??` в C#.

```quiz
id: null-compare
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH customers(name, age) AS (
      VALUES ('Анна', 31), ('Борис', NULL), ('Вера', 25), ('Глеб', NULL)
  )
  SELECT COUNT(*) FROM customers WHERE age <> 31;
answer: "1"
explain: |
  Под условие подходит только Вера. Для Бориса и Глеба `NULL <> 31` даёт «неизвестно», и `WHERE` их отбрасывает.
variants:
  - code: |
      WITH customers(name, age) AS (
          VALUES ('Анна', 31), ('Борис', NULL), ('Вера', 25), ('Глеб', NULL)
      )
      SELECT COUNT(*) FROM customers WHERE age = NULL;
    answer: "0"
    explain: |
      Сравнение с `NULL` через `=` всегда даёт «неизвестно», ни одна строка не проходит. Нужно `age IS NULL` — тогда было бы 2.
```

```quiz
id: where-and-or
type: choice
prompt: Нужны клиенты из Москвы или Казани, у которых age > 40. Какое условие верное?
options:
  - "WHERE (city = 'Москва' OR city = 'Казань') AND age > 40"
  - "WHERE city = 'Москва' OR city = 'Казань' AND age > 40"
  - "WHERE city = 'Москва' AND city = 'Казань' AND age > 40"
  - "WHERE city == 'Москва' || city == 'Казань' && age > 40"
answer: 0
explain: |
  `AND` выполняется раньше `OR`, поэтому без скобок условие на возраст относится только к Казани. Город не может быть одновременно двумя значениями, а `==` и `||` — не операторы сравнения и логики SQL.
variants:
  - prompt: Нужны клиенты не из Москвы, у которых возраст от 18 до 30 включительно. Какое условие верное?
    options:
      - "WHERE city <> 'Москва' AND age BETWEEN 18 AND 30"
      - "WHERE city <> 'Москва' OR age BETWEEN 18 AND 30"
      - "WHERE NOT city = 'Москва' AND age > 18 AND age < 30"
      - "WHERE city != 'Москва' AND age IN (18, 30)"
    answer: 0
    explain: |
      `BETWEEN` включает обе границы. Строгие `>` и `<` теряют 18 и 30, а `IN (18, 30)` проверяет только два значения.
```

```quiz
id: like-pattern
type: multi
prompt: Какие имена подойдут под условие name LIKE '_н%'?
options:
  - "Анна"
  - "Инна"
  - "Нина"
  - "Ян"
answer: [0, 1, 3]
explain: |
  `_` — ровно один любой символ, затем буква «н», затем `%` — что угодно, в том числе ничего. В «Нина» на втором месте «и», а не «н».
variants:
  - prompt: Какие имена подойдут под условие name ILIKE 'а%а'?
    options:
      - "Анна"
      - "алла"
      - "Ада"
      - "Анны"
    answer: [0, 1, 2]
    explain: |
      `ILIKE` не различает регистр. Имя должно начинаться и заканчиваться на «а»; «Анны» заканчивается на «ы».
```

::::

::::part Сортировка и ограничение

### ORDER BY

Строки таблицы **не имеют порядка**. Без `ORDER BY` база вернёт их в любом удобном ей порядке, и он может меняться от запуска к запуску. Если порядок важен — указывайте его явно:

```sql
SELECT name, age
FROM customers
ORDER BY age DESC, name;   -- по убыванию возраста, при равенстве — по имени
```

- `ASC` — по возрастанию (по умолчанию), `DESC` — по убыванию.
- Несколько столбцов: следующий учитывается при равенстве предыдущего, как `ThenBy`.
- `NULL` в PostgreSQL при `ASC` идут **в конце**, при `DESC` — **в начале**. Управлять этим можно явно: `NULLS FIRST` / `NULLS LAST`.

### LIMIT и OFFSET

`LIMIT 10` — вернуть не больше 10 строк, `OFFSET 20` — пропустить первые 20. Вместе они дают постраничный вывод: страница 3 по 10 записей — `LIMIT 10 OFFSET 20`. Как `Take` и `Skip` в LINQ.

`LIMIT` без `ORDER BY` почти всегда ошибка: «первые 10» неизвестно каких строк.

На больших таблицах `OFFSET` медленный: базе всё равно нужно перебрать пропускаемые строки. Для глубоких страниц используют «пагинацию по ключу»: `WHERE id > :последний_id ORDER BY id LIMIT 10`.

### Порядок выполнения

Пишется запрос в одном порядке, а выполняется в другом:

1. `FROM` — откуда брать строки;
2. `WHERE` — отфильтровать строки;
3. `SELECT` — вычислить столбцы результата;
4. `DISTINCT` — убрать повторы;
5. `ORDER BY` — отсортировать;
6. `LIMIT` / `OFFSET` — обрезать.

Отсюда следствие: псевдоним из `SELECT` (`age + 1 AS next_age`) **нельзя** использовать в `WHERE` — на этапе `WHERE` его ещё нет. А в `ORDER BY` — можно.

```quiz
id: order-limit
type: output
lang: sql
prompt: Что вернёт запрос? Введите имя.
code: |
  WITH customers(name, age) AS (
      VALUES ('Анна', 31), ('Борис', 45), ('Вера', 25), ('Глеб', 45)
  )
  SELECT name FROM customers ORDER BY age DESC, name LIMIT 1 OFFSET 1;
answer: "Глеб"
explain: |
  Порядок: Борис (45), Глеб (45), Анна (31), Вера (25) — при равном возрасте по имени. `OFFSET 1` пропускает Бориса, `LIMIT 1` берёт Глеба.
variants:
  - code: |
      WITH customers(name, age) AS (
          VALUES ('Анна', 31), ('Борис', NULL), ('Вера', 25)
      )
      SELECT name FROM customers ORDER BY age DESC LIMIT 1;
    answer: "Борис"
    explain: |
      При `DESC` значения `NULL` в PostgreSQL идут первыми. Чтобы получить Анну, нужно `ORDER BY age DESC NULLS LAST`.
```

```quiz
id: alias-where
type: find-bug
lang: sql
prompt: Запрос падает с ошибкой «column "next_age" does not exist». В какой строке ошибка?
code: |
  SELECT name, age + 1 AS next_age
  FROM customers
  WHERE next_age > 30
  ORDER BY next_age;
answer: 3
explain: |
  `WHERE` выполняется раньше `SELECT`, и псевдонима там ещё нет. Нужно повторить выражение: `WHERE age + 1 > 30`. В `ORDER BY` псевдоним использовать можно.
```

```quiz
id: page-offset
type: input
prompt: "Страницы по 20 записей нумеруются с 1. Какой OFFSET нужен для страницы 4? Введите число."
answer: "60"
explain: |
  Пропустить нужно три полные страницы: (4 − 1) · 20 = 60.
```

:::level middle

### Пагинация по ключу

`LIMIT 20 OFFSET 100000` заставляет базу прочитать и выбросить 100 000 строк. Пагинация по ключу (keyset) запоминает последнее значение сортировки и продолжает с него: `WHERE created_at < :last ORDER BY created_at DESC LIMIT 20`. С индексом по `created_at` это быстро на любой странице. Минус — нельзя перейти сразу на страницу 500.

### Сортировка строк и collation

Порядок строк зависит от **правил сравнения** (collation) базы: где-то «ё» стоит рядом с «е», где-то — после «я», заглавные идут раньше или вперемешку со строчными. Для стабильного результата в тестах порядок задают явно, например `ORDER BY name COLLATE "C"` — сравнение по кодам символов.

```quiz
id: keyset
type: choice
level: middle
prompt: Почему LIMIT 20 OFFSET 100000 работает медленно на большой таблице?
options:
  - "База всё равно должна перебрать 100 000 пропускаемых строк, прежде чем вернуть 20"
  - "LIMIT не работает с большими числами"
  - "OFFSET сортирует таблицу заново для каждой строки"
  - "Это не так, OFFSET работает мгновенно"
answer: 0
explain: |
  Пропуск не бесплатный. Пагинация по ключу (`WHERE id > :last ORDER BY id LIMIT 20`) начинает сразу с нужного места по индексу.
```

:::

::::

::::practice

```quiz
id: filter-task
type: sql
prompt: |
  Таблица `customers(id, name, city, age)`. Выведите имена и возраст клиентов из Москвы, которым 30 лет или больше. Отсортируйте по возрасту по убыванию, при равном возрасте — по имени.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text, city text, age int);
  INSERT INTO customers VALUES
      (1, 'Анна', 'Москва', 31), (2, 'Борис', 'Казань', 45),
      (3, 'Вера', 'Москва', NULL), (4, 'Глеб', 'Москва', 52),
      (5, 'Дина', 'Москва', 31), (6, 'Егор', 'Москва', 29);
solution: |
  SELECT name, age
  FROM customers
  WHERE city = 'Москва' AND age >= 30
  ORDER BY age DESC, name;
ordered: true
explain: |
  Вера отпадает: `NULL >= 30` — «неизвестно». Анна и Дина одного возраста, их порядок задаёт второй ключ сортировки.
variants:
  - prompt: |
      Таблица `customers(id, name, city, age)`. Выведите имена клиентов, у которых возраст неизвестен **или** меньше 30. Отсортируйте по имени.
    solution: |
      SELECT name
      FROM customers
      WHERE age IS NULL OR age < 30
      ORDER BY name;
    explain: |
      `age < 30` не находит строки с `NULL`, поэтому их нужно добавить отдельным условием `IS NULL`.
```

```quiz
id: page-task
type: sql
prompt: |
  Таблица `products(id, title, price)`. Товары показывают по 3 на страницу, от самых дорогих к дешёвым, при равной цене — по `id`. Выведите `title` и `price` для **второй** страницы.
setup: |
  CREATE TABLE products (id int PRIMARY KEY, title text, price numeric(10, 2));
  INSERT INTO products VALUES
      (1, 'Чайник', 2500), (2, 'Кружка', 450), (3, 'Тостер', 3200),
      (4, 'Ложка', 120), (5, 'Блендер', 4100), (6, 'Тарелка', 450),
      (7, 'Сковорода', 2500), (8, 'Нож', 990);
solution: |
  SELECT title, price
  FROM products
  ORDER BY price DESC, id
  LIMIT 3 OFFSET 3;
ordered: true
explain: |
  Первая страница — Блендер, Тостер, Чайник. Вторая начинается после трёх пропущенных: Сковорода, Нож, Кружка. Второй ключ `id` делает порядок одинаковым при каждом запросе.
variants:
  - prompt: |
      Таблица `products(id, title, price)`. Выведите названия товаров, которые стоят от 400 до 1000 включительно или название которых начинается на «Т». Отсортируйте по названию.
    solution: |
      SELECT title
      FROM products
      WHERE price BETWEEN 400 AND 1000 OR title LIKE 'Т%'
      ORDER BY title;
    explain: |
      `BETWEEN` включает границы, `LIKE 'Т%'` — названия, начинающиеся на «Т». Два условия объединены через `OR`.
```

::::

::::traps

- **Сравнение с `NULL` через `=` или `<>`** даёт «неизвестно». Используйте `IS NULL` / `IS NOT NULL`.
- **`<>` и `NOT IN` теряют строки с `NULL`**, а `NOT IN` со списком, где есть `NULL`, не вернёт ничего.
- **`AND` выполняется раньше `OR`** — ставьте скобки.
- **Без `ORDER BY` порядок строк не гарантирован**, `LIMIT` без `ORDER BY` — случайные строки.
- **`NULL` при сортировке:** в конце при `ASC`, в начале при `DESC`; есть `NULLS FIRST/LAST`.
- **Псевдоним из `SELECT` нельзя использовать в `WHERE`**, а в `ORDER BY` можно.
- **Строки — в одинарных кавычках**, двойные — для имён.
- **`BETWEEN` включает обе границы.**

::::

::::summary

```quiz
id: select-recall
type: recall
prompt: Как устроен запрос SELECT и какие ловушки связаны с NULL и сортировкой?
answer: |
  **Основа:** `SELECT столбцы FROM таблица WHERE условие ORDER BY … LIMIT … OFFSET …`. SQL декларативный, как LINQ. `AS` — псевдоним, `DISTINCT` — без повторов. Строки — `'…'`, имена — `"…"`.
  **WHERE:** `= <> < > <= >=`, `AND` раньше `OR` (скобки!), `BETWEEN` (включительно), `IN`, `LIKE` (`%` — сколько угодно символов, `_` — один), `ILIKE` без регистра.
  **NULL:** «неизвестно»; любое сравнение с NULL — NULL, `WHERE` отбрасывает такие строки. `IS NULL`, `IS NOT NULL`, `COALESCE`. `<>` и `NOT IN` теряют NULL.
  **Сортировка:** без `ORDER BY` порядок не гарантирован; `ASC`/`DESC`, несколько ключей; NULL в конце при ASC и в начале при DESC, `NULLS FIRST/LAST`. `LIMIT`/`OFFSET` — страницы, только с `ORDER BY`.
  **Порядок выполнения:** FROM → WHERE → SELECT → DISTINCT → ORDER BY → LIMIT; поэтому псевдоним нельзя в WHERE, но можно в ORDER BY.
  **Middle:** глубокий OFFSET медленный — пагинация по ключу; порядок строк зависит от collation.
```

::::

::::test

```quiz
id: test-declarative
type: choice
part: "Таблицы и первый запрос"
prompt: Что значит, что SQL — декларативный язык?
options:
  - "Запрос описывает, какой результат нужен, а как его получить, решает СУБД"
  - "Запросы выполняются построчно, как цикл"
  - "SQL не поддерживает условия"
  - "Каждый запрос нужно объявить заранее"
answer: 0
explain: |
  Как в LINQ: вы пишете «клиенты из Москвы», а не цикл с проверками. План поиска строит сама база.
```

```quiz
id: test-select-star
type: choice
part: "Таблицы и первый запрос"
prompt: Почему в коде приложения лучше перечислять столбцы, а не писать SELECT *?
options:
  - "Если в таблицу добавят или переставят столбцы, запрос продолжит возвращать то, что ожидает код, и не будет тянуть лишние данные"
  - "SELECT * запрещён в PostgreSQL"
  - "SELECT * возвращает только первый столбец"
  - "SELECT * всегда медленнее в 10 раз"
answer: 0
explain: |
  Явный список столбцов делает запрос устойчивым к изменениям схемы и не передаёт ненужные данные по сети.
```

```quiz
id: test-distinct
type: output
lang: sql
part: "Таблицы и первый запрос"
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH orders(customer, city) AS (
      VALUES ('Анна', 'Москва'), ('Анна', 'Москва'), ('Анна', 'Сочи'), ('Борис', 'Москва')
  )
  SELECT COUNT(*) FROM (SELECT DISTINCT customer, city FROM orders) AS t;
answer: "3"
explain: |
  `DISTINCT` сравнивает строки целиком, по всем выбранным столбцам: (Анна, Москва), (Анна, Сочи), (Борис, Москва).
```

```quiz
id: test-is-null
type: choice
part: "Фильтрация WHERE"
prompt: Как выбрать клиентов, у которых не указан телефон (phone)?
options:
  - "WHERE phone IS NULL"
  - "WHERE phone = NULL"
  - "WHERE phone == NULL"
  - "WHERE phone = ''"
answer: 0
explain: |
  Сравнение с `NULL` через `=` всегда «неизвестно». Пустая строка `''` — это значение, а не `NULL`.
variants:
  - prompt: Как выбрать клиентов, у которых телефон указан?
    options:
      - "WHERE phone IS NOT NULL"
      - "WHERE phone <> NULL"
      - "WHERE phone != NULL"
      - "WHERE NOT phone = NULL"
    answer: 0
    explain: |
      Все варианты с `<>`, `!=` и `NOT … = NULL` дают «неизвестно» для любой строки и ничего не возвращают.
```

```quiz
id: test-not-in-null
type: output
lang: sql
part: "Фильтрация WHERE"
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH t(x) AS (VALUES (1), (2), (3))
  SELECT COUNT(*) FROM t WHERE x NOT IN (1, NULL);
answer: "0"
explain: |
  `x NOT IN (1, NULL)` — это `x <> 1 AND x <> NULL`. Вторая часть всегда «неизвестно», поэтому ни одна строка не проходит фильтр.
```

```quiz
id: test-between
type: output
lang: sql
part: "Фильтрация WHERE"
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH t(age) AS (VALUES (17), (18), (25), (30), (31), (NULL))
  SELECT COUNT(*) FROM t WHERE age BETWEEN 18 AND 30;
answer: "3"
explain: |
  `BETWEEN` включает обе границы: 18, 25, 30. `NULL` не проходит никакое сравнение.
variants:
  - code: |
      WITH t(age) AS (VALUES (17), (18), (25), (30), (31), (NULL))
      SELECT COUNT(*) FROM t WHERE age IN (17, 31, NULL);
    answer: "2"
    explain: |
      `IN` находит 17 и 31. `NULL` в списке ничего не добавляет: с ним сравнение «неизвестно», а не «истина».
```

```quiz
id: test-coalesce
type: output
lang: sql
part: "Фильтрация WHERE"
prompt: Что вернёт запрос? Введите число.
code: |
  WITH t(bonus) AS (VALUES (100), (NULL), (50))
  SELECT SUM(COALESCE(bonus, 10)) FROM t;
answer: "160"
explain: |
  `COALESCE` заменяет `NULL` на 10: 100 + 10 + 50 = 160. Это аналог оператора `??` в C#.
```

```quiz
id: test-ilike
type: choice
part: "Фильтрация WHERE"
prompt: Чем ILIKE отличается от LIKE в PostgreSQL?
options:
  - "ILIKE сравнивает с шаблоном без учёта регистра"
  - "ILIKE работает только с числами"
  - "ILIKE ищет точное совпадение без шаблонов"
  - "Ничем, это синонимы"
answer: 0
explain: |
  `name ILIKE 'анна'` найдёт и «Анна», и «АННА». `LIKE` различает регистр.
```

```quiz
id: test-order-null
type: output
lang: sql
part: "Сортировка и ограничение"
prompt: Что вернёт запрос? Введите значения через запятую без пробелов.
code: |
  WITH t(x) AS (VALUES (3), (NULL), (1))
  SELECT string_agg(COALESCE(x::text, 'null'), ',' ORDER BY x) FROM t;
answer: "1,3,null"
explain: |
  При сортировке по возрастанию `NULL` в PostgreSQL идут последними. `string_agg` склеивает значения в строку в заданном порядке.
variants:
  - code: |
      WITH t(x) AS (VALUES (3), (NULL), (1))
      SELECT string_agg(COALESCE(x::text, 'null'), ',' ORDER BY x DESC) FROM t;
    answer: "null,3,1"
    explain: |
      При сортировке по убыванию `NULL` идут первыми. Изменить это можно через `NULLS LAST`.
```

```quiz
id: test-no-order
type: choice
part: "Сортировка и ограничение"
prompt: В каком порядке вернёт строки запрос SELECT * FROM customers без ORDER BY?
options:
  - "В любом: порядок не гарантирован и может меняться"
  - "В порядке добавления строк"
  - "По первичному ключу"
  - "По алфавиту первого столбца"
answer: 0
explain: |
  Часто строки идут в порядке вставки, но это случайность реализации. После обновлений или с другим планом запроса порядок изменится.
```

```quiz
id: test-exec-order
type: parsons
part: "Сортировка и ограничение"
prompt: Расположите этапы выполнения запроса в том порядке, в котором их выполняет база.
lines:
  - "FROM"
  - "WHERE"
  - "SELECT"
  - "ORDER BY"
  - "LIMIT"
explain: |
  Сначала выбираются строки таблицы, потом фильтруются, потом вычисляются столбцы результата, сортируются и обрезаются.
```

```quiz
id: test-keyset
type: choice
part: "Сортировка и ограничение"
level: middle
prompt: Как быстро получить следующую страницу ленты, отсортированной по id, если известен id последней показанной записи?
options:
  - "WHERE id > :last_id ORDER BY id LIMIT 20"
  - "ORDER BY id LIMIT 20 OFFSET :last_id"
  - "WHERE id = :last_id + 1"
  - "ORDER BY random() LIMIT 20"
answer: 0
explain: |
  Пагинация по ключу начинает чтение сразу после последней записи по индексу. `OFFSET` перебирал бы все пропущенные строки, а id могут идти с пропусками.
```

```quiz
id: test-collation
type: choice
part: "Сортировка и ограничение"
level: middle
prompt: Почему один и тот же ORDER BY name может давать разный порядок на разных серверах?
options:
  - "Порядок строк задаёт collation базы — правила сравнения символов, и они могут отличаться"
  - "ORDER BY сортирует случайно"
  - "PostgreSQL не сортирует текст"
  - "Порядок зависит от числа строк в таблице"
answer: 0
explain: |
  Collation определяет, где стоят заглавные буквы, «ё» и знаки. Для предсказуемого порядка можно указать `COLLATE "C"`.
```

::::
