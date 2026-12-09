---
id: pg.queries.joins
title: JOIN — соединение таблиц
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 2
requires: [pg.queries.select]
quickCheck: [inner-count, left-null, anti-join, join-multiply]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-split
type: choice
prompt: Почему заказы обычно хранят в отдельной таблице orders со столбцом customer_id, а не копируют имя и город клиента в каждый заказ?
options:
  - "Данные клиента хранятся в одном месте: при смене города не нужно править все его заказы"
  - "PostgreSQL запрещает больше пяти столбцов в таблице"
  - "Так запросы всегда работают быстрее"
  - "Чтобы заказ нельзя было найти по клиенту"
answer: 0
explain: |
  Копии одних и тех же данных расходятся при изменениях. Поэтому данные разносят по таблицам и связывают по ключу, а в запросе соединяют обратно через JOIN.
```

::::

::::part Ключи и INNER JOIN

### Данные в нескольких таблицах

В магазине есть клиенты и заказы. Заказ ссылается на клиента по его `id`:

**customers**

| id | name |
|---|---|
| 1 | Анна |
| 2 | Борис |
| 3 | Вера |

**orders**

| id | customer_id | total |
|---|---|---|
| 10 | 1 | 500 |
| 11 | 1 | 300 |
| 12 | 2 | 900 |
| 13 | NULL | 150 |

- `customers.id` — **первичный ключ** (primary key): уникальный идентификатор строки.
- `orders.customer_id` — **внешний ключ** (foreign key): ссылка на первичный ключ другой таблицы. У Веры заказов нет, а заказ 13 сделан без привязки к клиенту.

Это похоже на два списка объектов в C#, где у `Order` есть свойство `CustomerId`.

### INNER JOIN

Чтобы вывести заказы вместе с именами клиентов, таблицы **соединяют** по условию:

```sql
SELECT c.name, o.id, o.total
FROM orders AS o
JOIN customers AS c ON c.id = o.customer_id;
```

- `JOIN` (полностью — `INNER JOIN`) берёт пары строк из двух таблиц, для которых условие `ON` истинно.
- `o` и `c` — **псевдонимы таблиц**, чтобы не писать длинные имена. Когда столбец с таким именем есть в обеих таблицах (`id`), его обязательно уточняют: `c.id`, `o.id`.

Результат:

| name | id | total |
|---|---|---|
| Анна | 10 | 500 |
| Анна | 11 | 300 |
| Борис | 12 | 900 |

Вера пропала — у неё нет заказов. Заказ 13 тоже пропал — у него нет клиента (`NULL = 1` — «неизвестно»). **INNER JOIN оставляет только строки, у которых нашлась пара.**

Аналог в LINQ — `orders.Join(customers, o => o.CustomerId, c => c.Id, (o, c) => …)`.

### Как думать о JOIN

Представьте, что база перебирает все пары «заказ × клиент» и оставляет те, где условие выполнено. На деле она делает это умнее (индексы, хеш-таблицы), но результат такой же. Отсюда важное следствие: **если у строки несколько пар, она повторится несколько раз**. Анна встречается дважды, потому что у неё два заказа.

```quiz
id: inner-count
type: output
lang: sql
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера')),
       orders(id, customer_id) AS (VALUES (10, 1), (11, 1), (12, 2), (13, NULL))
  SELECT COUNT(*)
  FROM orders o
  JOIN customers c ON c.id = o.customer_id;
answer: "3"
explain: |
  Пары нашлись у заказов 10, 11 (Анна) и 12 (Борис). У Веры нет заказов, у заказа 13 нет клиента — INNER JOIN их отбрасывает.
variants:
  - code: |
      WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис')),
           orders(id, customer_id) AS (VALUES (10, 1), (11, 1), (12, 1), (13, 5))
      SELECT COUNT(*)
      FROM orders o
      JOIN customers c ON c.id = o.customer_id;
    answer: "3"
    explain: |
      Три заказа Анны нашли пару. Клиента с id 5 нет, Борис без заказов — они не попадают в результат.
```

```quiz
id: ambiguous
type: find-bug
lang: sql
prompt: Запрос падает с ошибкой «column reference "id" is ambiguous». В какой строке ошибка?
code: |
  SELECT id, c.name, o.total
  FROM orders o
  JOIN customers c ON c.id = o.customer_id;
answer: 1
explain: |
  Столбец `id` есть в обеих таблицах, и база не знает, какой взять. Нужно уточнить: `o.id` или `c.id`.
```

::::

::::part Внешние соединения

### LEFT JOIN

Часто нужно вывести **всех** клиентов, даже тех, у кого нет заказов. Для этого есть **внешнее** соединение:

```sql
SELECT c.name, o.id AS order_id
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id;
```

| name | order_id |
|---|---|
| Анна | 10 |
| Анна | 11 |
| Борис | 12 |
| Вера | NULL |

`LEFT JOIN` берёт **все строки левой таблицы** (той, что в `FROM`). Если пары нет, столбцы правой таблицы заполняются `NULL`. Вера осталась, вместо номера заказа — `NULL`.

Другие виды:

- `RIGHT JOIN` — все строки правой таблицы. Используется редко: проще поменять таблицы местами и написать `LEFT JOIN`.
- `FULL JOIN` — все строки обеих таблиц: и Вера без заказов, и заказ 13 без клиента.
- `CROSS JOIN` — все пары без условия (декартово произведение). 3 клиента × 4 заказа = 12 строк. Нужен редко, например чтобы получить все сочетания размеров и цветов.

### Поиск строк без пары

Классическая задача: «клиенты, которые ни разу не заказывали». Делаем `LEFT JOIN` и оставляем строки, где пара не нашлась:

```sql
SELECT c.name
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
WHERE o.id IS NULL;   -- пары не было
```

Такой приём называют **anti-join**. Проверяют столбец, который у найденной пары никогда не бывает `NULL`, — обычно первичный ключ правой таблицы.

### Ловушка: условие в WHERE ломает LEFT JOIN

Нужно: все клиенты и их заказы дороже 400. Кажется, достаточно добавить условие:

```sql
-- неправильно: Вера пропадёт
SELECT c.name, o.total
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
WHERE o.total > 400;
```

`WHERE` выполняется **после** соединения. У Веры `o.total` равен `NULL`, сравнение «неизвестно», и строка отбрасывается — `LEFT JOIN` превратился в обычный. Условие на правую таблицу нужно перенести в `ON`:

```sql
-- правильно: Вера останется с NULL
SELECT c.name, o.total
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id AND o.total > 400;
```

Правило: условие в `ON` решает, **какие строки правой таблицы считаются парой**; условие в `WHERE` фильтрует **готовый результат**. Для `INNER JOIN` разницы нет, для `LEFT JOIN` — огромная.

```quiz
id: left-null
type: output
lang: sql
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера')),
       orders(id, customer_id) AS (VALUES (10, 1), (11, 1), (12, 2))
  SELECT COUNT(*)
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id;
answer: "4"
explain: |
  Анна даёт две строки (два заказа), Борис — одну, Вера — одну с `NULL` вместо заказа. LEFT JOIN сохраняет всех клиентов.
variants:
  - code: |
      WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера')),
           orders(id, customer_id, total) AS (VALUES (10, 1, 500), (11, 1, 300), (12, 2, 900))
      SELECT COUNT(*)
      FROM customers c
      LEFT JOIN orders o ON o.customer_id = c.id
      WHERE o.total > 400;
    answer: "2"
    explain: |
      `WHERE` выполняется после соединения и отбрасывает строки с `NULL`: Веру и заказ Анны на 300. Остаются заказы 10 и 12 — LEFT JOIN фактически стал INNER.
```

```quiz
id: anti-join
type: choice
prompt: Какой запрос найдёт клиентов, у которых нет ни одного заказа?
options:
  - "SELECT c.name FROM customers c LEFT JOIN orders o ON o.customer_id = c.id WHERE o.id IS NULL"
  - "SELECT c.name FROM customers c JOIN orders o ON o.customer_id = c.id WHERE o.id IS NULL"
  - "SELECT c.name FROM customers c LEFT JOIN orders o ON o.customer_id = c.id WHERE o.id = NULL"
  - "SELECT c.name FROM customers c RIGHT JOIN orders o ON o.customer_id = c.id"
answer: 0
explain: |
  LEFT JOIN оставляет клиентов без пары с `NULL` в столбцах заказа, `IS NULL` выбирает именно их. INNER JOIN таких клиентов отбросил бы, а `= NULL` всегда «неизвестно».
variants:
  - prompt: Какой запрос найдёт товары, которые ни разу не попадали в заказы (таблица order_items со столбцом product_id)?
    options:
      - "SELECT p.title FROM products p LEFT JOIN order_items i ON i.product_id = p.id WHERE i.product_id IS NULL"
      - "SELECT p.title FROM products p JOIN order_items i ON i.product_id = p.id"
      - "SELECT p.title FROM products p LEFT JOIN order_items i ON i.product_id = p.id WHERE i.product_id = NULL"
      - "SELECT p.title FROM products p CROSS JOIN order_items i"
    answer: 0
    explain: |
      Anti-join: внешнее соединение и проверка, что пара не нашлась. CROSS JOIN выдаёт все сочетания без условия.
```

```quiz
id: on-vs-where
type: choice
prompt: "Нужны все клиенты и только их оплаченные заказы (status = 'paid'). Клиенты без оплаченных заказов тоже должны попасть в результат. Куда поставить условие на статус в запросе с LEFT JOIN orders?"
options:
  - "В ON: LEFT JOIN orders o ON o.customer_id = c.id AND o.status = 'paid'"
  - "В WHERE: WHERE o.status = 'paid'"
  - "В SELECT"
  - "Не важно: для LEFT JOIN условия в ON и WHERE работают одинаково"
answer: 0
explain: |
  Условие в `ON` выбирает, какие заказы считаются парой, и клиенты без пары остаются с `NULL`. В `WHERE` оно отбросило бы этих клиентов.
```

::::

::::part Несколько таблиц и размножение строк

### Цепочка соединений

Связь «многие ко многим» (заказ содержит много товаров, товар входит во много заказов) хранят через промежуточную таблицу `order_items(order_id, product_id, qty)`. Чтобы вывести, кто что купил, соединяют четыре таблицы:

```sql
SELECT c.name, p.title, i.qty
FROM customers c
JOIN orders o      ON o.customer_id = c.id
JOIN order_items i ON i.order_id = o.id
JOIN products p    ON p.id = i.product_id;
```

Соединения выполняются слева направо: каждое следующее присоединяется к результату предыдущих.

### Размножение строк

Самая коварная ошибка с JOIN — **неожиданное размножение строк**. Если у клиента 3 заказа и 2 адреса, а вы соединили клиентов и с заказами, и с адресами, получится 3 × 2 = 6 строк на клиента. Сумма заказов, посчитанная по такому результату, окажется в два раза больше настоящей.

Как защититься:

- понимать, сколько пар у строки в каждом соединении («один к одному», «один ко многим»);
- проверять количество строк результата;
- агрегировать данные в подзапросе **до** соединения, а не после.

### Самосоединение

Таблицу можно соединить саму с собой — например, сотрудники и их руководители в одной таблице `employees(id, name, manager_id)`:

```sql
SELECT e.name AS employee, m.name AS manager
FROM employees e
LEFT JOIN employees m ON m.id = e.manager_id;
```

Псевдонимы `e` и `m` здесь обязательны: это одна таблица в двух ролях.

```quiz
id: join-multiply
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH orders(customer_id, total) AS (VALUES (1, 100), (1, 200)),
       addresses(customer_id, city) AS (VALUES (1, 'Москва'), (1, 'Тверь'), (1, 'Сочи'))
  SELECT SUM(o.total)
  FROM orders o
  JOIN addresses a ON a.customer_id = o.customer_id;
answer: "900"
explain: |
  Каждый из двух заказов соединился с тремя адресами — 6 строк, и каждая сумма посчитана трижды: (100 + 200) · 3 = 900 вместо 300.
variants:
  - code: |
      WITH orders(customer_id, total) AS (VALUES (1, 100), (1, 200), (1, 300)),
           phones(customer_id, phone) AS (VALUES (1, '111'), (1, '222'))
      SELECT COUNT(*)
      FROM orders o
      JOIN phones p ON p.customer_id = o.customer_id;
    answer: "6"
    explain: |
      Три заказа × два телефона = 6 строк. Если потом считать по ним число заказов или сумму, результат будет завышен вдвое.
```

```quiz
id: self-join
type: output
lang: sql
prompt: Что вернёт запрос? Введите имя.
code: |
  WITH employees(id, name, manager_id) AS (
      VALUES (1, 'Ольга', NULL), (2, 'Пётр', 1), (3, 'Роман', 2)
  )
  SELECT m.name
  FROM employees e
  JOIN employees m ON m.id = e.manager_id
  WHERE e.name = 'Роман';
answer: "Пётр"
explain: |
  У Романа `manager_id = 2`, а сотрудник с id 2 — Пётр. Таблица соединена сама с собой: `e` — сотрудник, `m` — его руководитель.
```

:::level middle

### Как база выполняет JOIN

У PostgreSQL три основных алгоритма соединения, план выбирает оптимизатор:

- **Nested Loop** — для каждой строки слева ищет пары справа (быстро, если справа есть индекс по ключу соединения и строк слева мало);
- **Hash Join** — строит хеш-таблицу по меньшей таблице и проходит по большей, как приём с `Dictionary` в C# (хорош для больших таблиц без индексов);
- **Merge Join** — сливает две отсортированные по ключу последовательности, как слияние двух отсортированных массивов.

Увидеть выбранный алгоритм можно через `EXPLAIN`. Индекс по внешнему ключу (`orders.customer_id`) PostgreSQL **не создаёт сам** — его добавляют вручную, иначе соединения и удаления клиентов будут медленными.

```quiz
id: hash-join
type: choice
level: middle
prompt: На чём основан Hash Join в PostgreSQL?
options:
  - "Строит хеш-таблицу по ключу соединения одной таблицы и ищет в ней строки другой"
  - "Сортирует обе таблицы и сливает их"
  - "Для каждой строки одной таблицы перебирает все строки другой"
  - "Хеширует весь результат запроса для кэша"
answer: 0
explain: |
  Это тот же приём «запомни, что видел», что со словарём в C#: построение — O(n), поиск пары — O(1) в среднем.
```

:::

::::

::::practice

```quiz
id: join-task
type: sql
prompt: |
  Таблицы `customers(id, name)` и `orders(id, customer_id, total)`. Выведите имя клиента и сумму каждого его заказа для заказов дороже 400. Отсортируйте по сумме по убыванию.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text);
  CREATE TABLE orders (id int PRIMARY KEY, customer_id int REFERENCES customers(id), total numeric(10, 2));
  INSERT INTO customers VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера'), (4, 'Глеб');
  INSERT INTO orders VALUES
      (10, 1, 500), (11, 1, 300), (12, 2, 900), (13, NULL, 1500),
      (14, 4, 450), (15, 2, 120);
solution: |
  SELECT c.name, o.total
  FROM orders o
  JOIN customers c ON c.id = o.customer_id
  WHERE o.total > 400
  ORDER BY o.total DESC;
ordered: true
explain: |
  INNER JOIN отбрасывает заказ 13 без клиента, хоть он и самый дорогой. Фильтр по сумме можно писать в `WHERE`: для внутреннего соединения это то же, что в `ON`.
variants:
  - prompt: |
      Таблицы `customers(id, name)` и `orders(id, customer_id, total)`. Выведите имена клиентов, у которых нет ни одного заказа. Отсортируйте по имени.
    solution: |
      SELECT c.name
      FROM customers c
      LEFT JOIN orders o ON o.customer_id = c.id
      WHERE o.id IS NULL
      ORDER BY c.name;
    explain: |
      Anti-join: LEFT JOIN сохраняет клиентов без пары, а `o.id IS NULL` оставляет только их. Это Вера.
```

```quiz
id: left-task
type: sql
prompt: |
  Таблицы `customers(id, name)` и `orders(id, customer_id, total, status)`. Выведите **всех** клиентов и номера их **оплаченных** заказов (`status = 'paid'`). Если оплаченных заказов нет, номер должен быть `NULL`. Отсортируйте по имени, затем по номеру заказа.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text);
  CREATE TABLE orders (id int PRIMARY KEY, customer_id int REFERENCES customers(id), total numeric(10, 2), status text);
  INSERT INTO customers VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера');
  INSERT INTO orders VALUES
      (10, 1, 500, 'paid'), (11, 1, 300, 'new'), (12, 2, 900, 'new'),
      (13, 1, 250, 'paid');
solution: |
  SELECT c.name, o.id
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id AND o.status = 'paid'
  ORDER BY c.name, o.id;
ordered: true
explain: |
  Условие на статус стоит в `ON`: оно выбирает, какие заказы считаются парой. Борис и Вера остаются с `NULL`. В `WHERE` то же условие выбросило бы их из результата.
variants:
  - prompt: |
      Таблица `employees(id, name, manager_id)`. Выведите имя каждого сотрудника и имя его руководителя; у кого руководителя нет, во втором столбце — `NULL`. Отсортируйте по имени сотрудника.
    setup: |
      CREATE TABLE employees (id int PRIMARY KEY, name text, manager_id int REFERENCES employees(id));
      INSERT INTO employees VALUES
          (1, 'Ольга', NULL), (2, 'Пётр', 1), (3, 'Роман', 2), (4, 'Анна', 1);
    solution: |
      SELECT e.name, m.name
      FROM employees e
      LEFT JOIN employees m ON m.id = e.manager_id
      ORDER BY e.name;
    explain: |
      Самосоединение: `e` — сотрудник, `m` — руководитель. LEFT JOIN нужен, чтобы Ольга без руководителя осталась в результате.
```

::::

::::traps

- **INNER JOIN теряет строки без пары** — и клиентов без заказов, и заказы с `NULL` во внешнем ключе.
- **Условие на правую таблицу в `WHERE` превращает LEFT JOIN в INNER.** Переносите его в `ON`.
- **Строка с несколькими парами повторяется** — суммы после соединения с «многими» завышаются.
- **Неоднозначные столбцы** (`id`) уточняйте псевдонимом таблицы.
- **Anti-join** — `LEFT JOIN … WHERE правая.id IS NULL`.
- **RIGHT JOIN** почти всегда заменяют LEFT JOIN с переставленными таблицами.
- **Индекс по внешнему ключу** PostgreSQL сам не создаёт.

::::

::::summary

```quiz
id: joins-recall
type: recall
prompt: Какие бывают JOIN и какие с ними связаны ловушки?
answer: |
  **Ключи:** первичный ключ — уникальный id строки; внешний ключ — ссылка на первичный ключ другой таблицы.
  **INNER JOIN:** только пары, для которых условие `ON` истинно; строки без пары (и с `NULL` в ключе) пропадают. Псевдонимы таблиц, уточнение одинаковых столбцов.
  **LEFT JOIN:** все строки левой таблицы, у строк без пары — `NULL` в столбцах правой. RIGHT — наоборот, FULL — все строки обеих, CROSS — все пары.
  **Anti-join:** `LEFT JOIN … WHERE правая.id IS NULL` — строки без пары.
  **ON или WHERE:** `ON` решает, что считается парой; `WHERE` фильтрует готовый результат. Условие на правую таблицу в `WHERE` превращает LEFT в INNER.
  **Размножение:** строка повторяется для каждой пары; соединение с двумя «многими» перемножает строки и завышает суммы — агрегировать до соединения.
  **Самосоединение:** одна таблица под двумя псевдонимами (сотрудник и руководитель).
  **Middle:** Nested Loop, Hash Join, Merge Join; индекс на внешний ключ создают вручную.
```

::::

::::test

```quiz
id: test-fk
type: choice
part: "Ключи и INNER JOIN"
prompt: Что такое внешний ключ?
options:
  - "Столбец, который ссылается на первичный ключ другой (или той же) таблицы"
  - "Ключ шифрования базы данных"
  - "Уникальный идентификатор строки в своей таблице"
  - "Столбец, по которому таблица отсортирована"
answer: 0
explain: |
  `orders.customer_id` ссылается на `customers.id`. Уникальный идентификатор строки своей таблицы — это первичный ключ.
```

```quiz
id: test-inner-drop
type: multi
part: "Ключи и INNER JOIN"
prompt: Какие строки НЕ попадут в результат orders JOIN customers ON customers.id = orders.customer_id?
options:
  - "Клиенты без заказов"
  - "Заказы, у которых customer_id равен NULL"
  - "Заказы, у которых customer_id указывает на несуществующего клиента"
  - "Заказы существующих клиентов"
answer: [0, 1, 2]
explain: |
  Внутреннее соединение оставляет только строки, у которых нашлась пара. Сравнение с `NULL` даёт «неизвестно», и пары нет.
```

```quiz
id: test-repeat
type: output
lang: sql
part: "Ключи и INNER JOIN"
prompt: Сколько раз имя Анна встретится в результате? Введите число.
code: |
  WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис')),
       orders(id, customer_id) AS (VALUES (10, 1), (11, 1), (12, 1), (13, 2))
  SELECT COUNT(*)
  FROM customers c
  JOIN orders o ON o.customer_id = c.id
  WHERE c.name = 'Анна';
answer: "3"
explain: |
  Строка клиента повторяется для каждого найденного заказа: у Анны их три.
```

```quiz
id: test-left
type: choice
part: "Внешние соединения"
prompt: Что делает LEFT JOIN со строкой левой таблицы, для которой нет пары справа?
options:
  - "Оставляет её, заполняя столбцы правой таблицы значениями NULL"
  - "Удаляет её из результата"
  - "Соединяет её со всеми строками правой таблицы"
  - "Бросает ошибку"
answer: 0
explain: |
  В этом отличие от INNER JOIN: все строки левой таблицы сохраняются.
```

```quiz
id: test-full
type: output
lang: sql
part: "Внешние соединения"
prompt: Сколько строк вернёт запрос? Введите число.
code: |
  WITH a(id) AS (VALUES (1), (2), (3)),
       b(id) AS (VALUES (2), (3), (4), (5))
  SELECT COUNT(*) FROM a FULL JOIN b ON b.id = a.id;
answer: "5"
explain: |
  Пары: 2 и 3. Без пары слева — 1, справа — 4 и 5. FULL JOIN сохраняет всех: 2 + 1 + 2 = 5 строк.
variants:
  - code: |
      WITH a(id) AS (VALUES (1), (2), (3)),
           b(id) AS (VALUES (2), (3), (4), (5))
      SELECT COUNT(*) FROM a CROSS JOIN b;
    answer: "12"
    explain: |
      CROSS JOIN выдаёт все пары без условия: 3 × 4 = 12.
```

```quiz
id: test-where-kills
type: find-bug
lang: sql
part: "Внешние соединения"
prompt: Запрос должен вернуть всех клиентов и их заказы за 2026 год, включая клиентов без таких заказов, но клиенты без заказов пропадают. В какой строке ошибка?
code: |
  SELECT c.name, o.id
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id
  WHERE o.created_at >= '2026-01-01';
answer: [3, 4]
explain: |
  `WHERE` выполняется после соединения и отбрасывает строки с `NULL` в `o.created_at`. Условие нужно перенести в `ON` (строка 3): `ON o.customer_id = c.id AND o.created_at >= '2026-01-01'`.
```

```quiz
id: test-anti
type: output
lang: sql
part: "Внешние соединения"
prompt: Что вернёт запрос? Введите имена через запятую без пробелов.
code: |
  WITH customers(id, name) AS (VALUES (1, 'Анна'), (2, 'Борис'), (3, 'Вера'), (4, 'Глеб')),
       orders(id, customer_id) AS (VALUES (10, 1), (11, 3))
  SELECT string_agg(c.name, ',' ORDER BY c.name)
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id
  WHERE o.id IS NULL;
answer: "Борис,Глеб"
explain: |
  Anti-join оставляет клиентов, для которых не нашлось ни одного заказа.
```

```quiz
id: test-right
type: choice
part: "Внешние соединения"
prompt: Чем можно заменить a RIGHT JOIN b ON условие?
options:
  - "b LEFT JOIN a ON условие"
  - "a LEFT JOIN b ON условие"
  - "a INNER JOIN b ON условие"
  - "a CROSS JOIN b"
answer: 0
explain: |
  RIGHT JOIN сохраняет все строки правой таблицы. Если поменять таблицы местами, это обычный LEFT JOIN — так запросы читаются проще.
```

```quiz
id: test-many-to-many
type: choice
part: "Несколько таблиц и размножение строк"
prompt: Как хранят связь «многие ко многим» — например, студенты и курсы?
options:
  - "Через промежуточную таблицу с двумя внешними ключами: student_id и course_id"
  - "Списком id курсов в одной текстовой ячейке студента"
  - "Копией всех данных курса в таблице студентов"
  - "Это невозможно в реляционной базе"
answer: 0
explain: |
  Каждая строка промежуточной таблицы — одна связь «студент записан на курс». Списки в ячейке нельзя нормально соединять, индексировать и проверять.
```

```quiz
id: test-multiply-sum
type: choice
part: "Несколько таблиц и размножение строк"
prompt: Клиента соединили с заказами (3 шт.) и с адресами (2 шт.), затем посчитали SUM(orders.total). Что не так?
options:
  - "Каждый заказ повторился дважды — по разу на адрес, и сумма завышена вдвое"
  - "Сумма верная: JOIN не меняет число строк"
  - "Запрос не выполнится: нельзя соединять больше двух таблиц"
  - "Сумма занижена: часть заказов потеряется"
answer: 0
explain: |
  3 × 2 = 6 строк. Сумму заказов нужно считать в подзапросе до соединения с адресами или не соединять адреса вовсе.
```

```quiz
id: test-self
type: choice
part: "Несколько таблиц и размножение строк"
prompt: Зачем при самосоединении таблицы employees обязательно давать ей два разных псевдонима?
options:
  - "Это одна таблица в двух ролях, и без псевдонимов нельзя отличить столбцы сотрудника от столбцов руководителя"
  - "Псевдонимы ускоряют запрос"
  - "PostgreSQL требует псевдонимы в любом JOIN"
  - "Чтобы результат был отсортирован"
answer: 0
explain: |
  `e.name` — имя сотрудника, `m.name` — имя руководителя. Без псевдонимов обе ссылки были бы `employees.name`.
```

```quiz
id: test-fk-index
type: choice
part: "Несколько таблиц и размножение строк"
level: middle
prompt: Создаёт ли PostgreSQL автоматически индекс по столбцу внешнего ключа orders.customer_id?
options:
  - "Нет, его нужно создать вручную, иначе соединения и удаления клиентов могут быть медленными"
  - "Да, всегда"
  - "Да, если таблица больше 1000 строк"
  - "Внешние ключи вообще нельзя индексировать"
answer: 0
explain: |
  Индекс создаётся автоматически только для первичного ключа и ограничений `UNIQUE`. Внешний ключ проверяется по индексу на стороне `customers.id`, но поиск заказов клиента без своего индекса — полный перебор.
```

```quiz
id: test-join-algos
type: choice
part: "Несколько таблиц и размножение строк"
level: middle
prompt: Какой алгоритм соединения похож на слияние двух отсортированных массивов?
options:
  - "Merge Join"
  - "Hash Join"
  - "Nested Loop"
  - "Cross Join"
answer: 0
explain: |
  Merge Join идёт двумя указателями по двум последовательностям, отсортированным по ключу соединения.
```

::::
