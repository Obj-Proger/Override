---
id: pg.design.tables
title: Таблицы, типы и ограничения
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 1
requires: [pg.queries.window]
quickCheck: [money-type, fk-on-delete, unique-null, check-constraint]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-guard
type: choice
prompt: Приложение проверяет, что email пользователя уникален, перед вставкой. Почему этого мало и проверку дублируют ограничением в базе?
options:
  - "Два запроса могут одновременно пройти проверку и вставить одинаковый email; база с ограничением UNIQUE этого не допустит"
  - "База проверяет быстрее, а в приложении проверка не нужна"
  - "Иначе email нельзя будет найти"
  - "Проверку в приложении нельзя написать"
answer: 0
explain: |
  Между «проверил» и «вставил» может вклиниться другой запрос. Ограничение в базе — последний рубеж, который действует для всех клиентов и всех запросов.
```

::::

::::part Создание таблиц и типы данных

### CREATE TABLE

Таблицу описывают командой **DDL** (Data Definition Language — язык описания данных):

```sql
CREATE TABLE customers (
    id         bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    email      text NOT NULL UNIQUE,
    name       text NOT NULL,
    birth_date date,
    balance    numeric(12, 2) NOT NULL DEFAULT 0,
    created_at timestamptz NOT NULL DEFAULT now()
);
```

Для каждого столбца указывают имя, **тип** и **ограничения**. Тип решает, какие значения допустимы, сколько места они занимают и как сравниваются.

### Основные типы PostgreSQL

| Что хранить | Тип | Заметки |
|---|---|---|
| целые | `integer` (4 байта), `bigint` (8 байт) | `smallint` почти не нужен |
| деньги, точные дроби | `numeric(12, 2)` | 12 цифр всего, 2 после точки; без ошибок округления |
| приближённые дроби | `double precision`, `real` | как `double` и `float` в C#: `0.1 + 0.2 ≠ 0.3` |
| текст | `text`, `varchar(n)` | в PostgreSQL `text` не медленнее `varchar` |
| да/нет | `boolean` | `true`, `false`, `NULL` |
| дата | `date` | без времени |
| момент времени | `timestamptz` | хранится в UTC, показывается в часовом поясе сессии |
| дата и время «на стене» | `timestamp` | без часового пояса — легко перепутать |
| идентификатор | `uuid` | 128 бит, как `Guid` |
| JSON | `jsonb` | двоичный JSON с индексами |

Правила, которые спрашивают на собеседованиях:

- **Деньги — `numeric`, не `double precision`.** Двоичная дробь не хранит 0.1 точно, и копейки «уплывают». В C# этому соответствует `decimal`.
- **Момент события — `timestamptz`.** Тип `timestamp` без пояса не знает, в каком городе было «10:00», и при переезде сервера или пользователя время ломается.
- **`varchar(n)` нужен, только если ограничение длины — правило предметной области.** По скорости он не выигрывает у `text`.

### Автоматический id

`GENERATED ALWAYS AS IDENTITY` — столбец, значения которого база выдаёт сама: 1, 2, 3… Это современная замена старому `serial`. Значения берутся из **последовательности** и не переиспользуются: после удаления строк и откатов транзакций в нумерации остаются **дыры**. Полагаться на «id без пропусков» нельзя.

Альтернатива — `uuid`: его можно сгенерировать в приложении ещё до вставки, и он не раскрывает число записей. Минусы — 16 байт вместо 8 и хуже локальность в индексе (новые случайные значения разбросаны по всему индексу).

### ALTER TABLE и DROP TABLE

Структуру меняют командами `ALTER TABLE`:

```sql
ALTER TABLE customers ADD COLUMN phone text;
ALTER TABLE customers ALTER COLUMN name SET NOT NULL;
ALTER TABLE customers DROP COLUMN birth_date;
```

`DROP TABLE customers` удаляет таблицу вместе с данными. В реальных проектах структуру меняют через **миграции** — пронумерованные скрипты, которые применяются по порядку на всех окружениях (в .NET это делает EF Core).

```quiz
id: money-type
type: choice
prompt: Какой тип выбрать для суммы заказа в рублях с копейками?
options:
  - "numeric(12, 2)"
  - "double precision"
  - "real"
  - "integer"
answer: 0
explain: |
  `numeric` хранит десятичные дроби точно, как `decimal` в C#. Двоичные `double precision` и `real` дают ошибки округления. `integer` без копеек подойдёт, только если хранить сумму в копейках.
variants:
  - prompt: Какой тип выбрать для момента, когда пользователь оформил заказ?
    options:
      - "timestamptz"
      - "timestamp"
      - "date"
      - "text"
    answer: 0
    explain: |
      `timestamptz` фиксирует момент времени однозначно (в UTC) и показывает его в нужном поясе. `timestamp` без пояса не знает, где было «10:00», а `date` теряет время.
```

```quiz
id: float-sum
type: output
lang: sql
prompt: Что вернёт запрос? Введите два значения через пробел.
code: |
  SELECT 0.1::double precision + 0.2 = 0.3,
         0.1::numeric + 0.2 = 0.3;
answer: "false true"
explain: |
  Двоичная дробь `double precision` не хранит 0.1 и 0.2 точно, и сумма чуть отличается от 0.3. `numeric` считает в десятичной системе без ошибок.
```

```quiz
id: identity-gaps
type: choice
prompt: Почему в столбце id с GENERATED AS IDENTITY бывают пропуски (1, 2, 5, 6…)?
options:
  - "Значения последовательности не возвращаются при удалении строк и откате транзакций"
  - "Это ошибка базы, её нужно исправить"
  - "Так база экономит место"
  - "IDENTITY выдаёт только простые числа"
answer: 0
explain: |
  Последовательность только растёт: выданное значение не возвращается, даже если вставка откатилась. Поэтому id — просто уникальная метка, а не номер по порядку.
```

::::

::::part Ограничения

### Зачем ограничения

**Ограничения** (constraints) — правила, которые база проверяет при каждой вставке и изменении. Нарушение — ошибка, и данные не меняются. Это защищает от багов в любом из приложений, которые пишут в базу, и от гонок между запросами.

### NOT NULL и DEFAULT

- `NOT NULL` — значение обязательно.
- `DEFAULT значение` — что подставить, если столбец не указан при вставке (`DEFAULT 0`, `DEFAULT now()`).

Делайте столбцы `NOT NULL` везде, где отсутствие значения не имеет смысла. Каждый столбец, допускающий `NULL`, — это лишние ветки с трёхзначной логикой в запросах.

### PRIMARY KEY

**Первичный ключ** — уникальный и не `NULL` идентификатор строки. У таблицы он один (но может состоять из нескольких столбцов — **составной** ключ, например `PRIMARY KEY (order_id, product_id)` в таблице позиций заказа). PostgreSQL автоматически создаёт для него индекс.

### UNIQUE

`UNIQUE` запрещает повторяющиеся значения: `email text UNIQUE`. Тоже создаёт индекс. Может быть по нескольким столбцам: `UNIQUE (company_id, inn)`.

Тонкость: `NULL` не равен `NULL`, поэтому **несколько строк с `NULL` в уникальном столбце допустимы**. Если нужно иначе — `UNIQUE NULLS NOT DISTINCT` (PostgreSQL 15+) или `NOT NULL`.

### CHECK

`CHECK (условие)` — произвольное правило для строки:

```sql
price numeric(10, 2) NOT NULL CHECK (price >= 0),
CHECK (end_date > start_date)
```

Условие, которое дало `NULL`, считается **выполненным**: `CHECK (price >= 0)` пропустит `price = NULL`. От `NULL` защищает только `NOT NULL`.

### FOREIGN KEY

**Внешний ключ** гарантирует, что ссылка ведёт на существующую строку:

```sql
CREATE TABLE orders (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id bigint NOT NULL REFERENCES customers(id) ON DELETE RESTRICT,
    total       numeric(12, 2) NOT NULL CHECK (total >= 0)
);
```

Нельзя вставить заказ с несуществующим `customer_id`. А что делать при **удалении** клиента, у которого есть заказы, задаёт `ON DELETE`:

- `RESTRICT` / `NO ACTION` (по умолчанию) — запретить удаление, пока есть ссылки;
- `CASCADE` — удалить и все ссылающиеся строки (заказы клиента). Удобно для «частей целого» (позиции заказа при удалении заказа), опасно для важных данных;
- `SET NULL` — обнулить ссылку (столбец должен допускать `NULL`);
- `SET DEFAULT` — поставить значение по умолчанию.

Напомним: индекс на столбец внешнего ключа (`orders.customer_id`) PostgreSQL сам **не создаёт**.

```quiz
id: fk-on-delete
type: choice
prompt: "Таблица order_items ссылается на orders. При удалении заказа его позиции тоже должны исчезнуть. Какой ON DELETE выбрать для order_items.order_id?"
options:
  - "ON DELETE CASCADE"
  - "ON DELETE RESTRICT"
  - "ON DELETE SET NULL"
  - "Внешний ключ не нужен"
answer: 0
explain: |
  Позиции — часть заказа и без него не имеют смысла, поэтому удаляются каскадно. `RESTRICT` запретил бы удалять заказ с позициями, `SET NULL` оставил бы позиции-«сироты».
variants:
  - prompt: "Таблица orders ссылается на customers. Клиента с заказами удалять нельзя: заказы нужны для бухгалтерии. Какой ON DELETE выбрать?"
    options:
      - "ON DELETE RESTRICT (или поведение по умолчанию)"
      - "ON DELETE CASCADE"
      - "ON DELETE SET NULL"
      - "Не создавать внешний ключ"
    answer: 0
    explain: |
      `CASCADE` молча удалил бы историю заказов. `RESTRICT` вернёт ошибку, и удалить клиента получится только сознательно, разобравшись с заказами.
```

```quiz
id: unique-null
type: output
lang: sql
prompt: Сколько строк окажется в таблице? Введите число.
code: |
  CREATE TEMP TABLE users (email text UNIQUE);
  INSERT INTO users VALUES ('a@x.ru'), (NULL), (NULL), ('b@x.ru');
  SELECT COUNT(*) FROM users;
answer: "4"
explain: |
  `NULL` не равен другому `NULL`, поэтому `UNIQUE` разрешает несколько строк без email. Повторное `'a@x.ru'` вызвало бы ошибку.
```

```quiz
id: check-constraint
type: choice
prompt: "Столбец price numeric CHECK (price >= 0) без NOT NULL. Какие вставки пройдут?"
options:
  - "price = 10 и price = NULL"
  - "Только price = 10"
  - "price = 10 и price = -5"
  - "Только price = NULL"
answer: 0
explain: |
  `CHECK` отвергает строку, только если условие ложно. Для `NULL` условие «неизвестно», и строка проходит. От `NULL` защищает отдельное ограничение `NOT NULL`.
variants:
  - prompt: Какое ограничение не даст вставить строку, где end_date раньше start_date?
    options:
      - "CHECK (end_date > start_date)"
      - "UNIQUE (start_date, end_date)"
      - "NOT NULL"
      - "FOREIGN KEY"
    answer: 0
    explain: |
      `CHECK` проверяет произвольное условие для строки, в том числе сравнение двух её столбцов.
```

:::level middle

### Ограничения на работающей базе

Добавить `NOT NULL` или `CHECK` к большой таблице — значит проверить все её строки под блокировкой. Для внешних ключей и `CHECK` есть приём: `ADD CONSTRAINT … NOT VALID` (новые строки проверяются сразу, старые — нет), а затем `VALIDATE CONSTRAINT` отдельной командой, которая не блокирует запись.

### Отложенные ограничения

`DEFERRABLE INITIALLY DEFERRED` переносит проверку внешнего ключа или уникальности на момент `COMMIT`. Это нужно, когда в одной транзакции строки временно нарушают правило — например, две записи меняются местами по уникальному полю «позиция».

### Исключающие ограничения

`EXCLUDE USING gist (room WITH =, during WITH &&)` запрещает пересекающиеся интервалы бронирования одной комнаты — то, что `UNIQUE` выразить не может.

```quiz
id: not-valid
type: choice
level: middle
prompt: Зачем добавлять ограничение с NOT VALID, а потом отдельно выполнять VALIDATE CONSTRAINT?
options:
  - "Чтобы не держать долгую блокировку записи, пока проверяются все старые строки большой таблицы"
  - "Чтобы ограничение никогда не проверялось"
  - "NOT VALID ускоряет запросы на чтение"
  - "Так ограничение проверяется только на старых строках"
answer: 0
explain: |
  С `NOT VALID` новые строки проверяются сразу, а проверка существующих идёт отдельной командой, которая не мешает вставкам и изменениям.
```

:::

::::

::::practice

```quiz
id: duplicates-task
type: sql
prompt: |
  Таблица `users(id, email)`. Перед тем как добавить ограничение `UNIQUE` на email без учёта регистра, нужно найти дубликаты. Выведите email в нижнем регистре (`lower(email)`) и число записей с ним — только для повторяющихся. Отсортируйте по email.
setup: |
  CREATE TABLE users (id int PRIMARY KEY, email text NOT NULL);
  INSERT INTO users VALUES
      (1, 'anna@mail.ru'), (2, 'Boris@mail.ru'), (3, 'ANNA@mail.ru'),
      (4, 'vera@mail.ru'), (5, 'boris@MAIL.ru'), (6, 'anna@mail.ru');
solution: |
  SELECT lower(email), COUNT(*)
  FROM users
  GROUP BY lower(email)
  HAVING COUNT(*) > 1
  ORDER BY 1;
explain: |
  Группировка по выражению `lower(email)` собирает варианты одного адреса в разном регистре. `HAVING` оставляет группы, где записей больше одной: anna — 3, boris — 2.
variants:
  - prompt: |
      Таблица `users(id, email)`. Перед добавлением ограничения нужно найти записи-дубликаты, которые придётся удалить. Выведите `id` всех записей, у которых есть запись с тем же email без учёта регистра и **меньшим** `id`. Отсортируйте по `id`.
    solution: |
      SELECT u.id
      FROM users u
      WHERE EXISTS (
          SELECT 1 FROM users x
          WHERE lower(x.email) = lower(u.email) AND x.id < u.id
      )
      ORDER BY u.id;
    explain: |
      Запись — дубликат, если раньше неё уже есть такой же адрес. Первые записи (1, 2, 4) остаются, удалять нужно 3, 5 и 6.
```

```quiz
id: orphans-task
type: sql
prompt: |
  В старой базе у таблицы `orders(id, customer_id, total)` не было внешнего ключа на `customers(id)`, и появились заказы с несуществующими клиентами. Прежде чем добавить ограничение, выведите `id` таких заказов (заказы с `customer_id`, равным `NULL`, не считаются — внешний ключ их пропускает). Отсортируйте по `id`.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text);
  CREATE TABLE orders (id int PRIMARY KEY, customer_id int, total numeric(10, 2));
  INSERT INTO customers VALUES (1, 'Анна'), (2, 'Борис');
  INSERT INTO orders VALUES (10, 1, 500), (11, 7, 300), (12, 2, 900), (13, NULL, 100), (14, 9, 50);
solution: |
  SELECT o.id
  FROM orders o
  WHERE o.customer_id IS NOT NULL
    AND NOT EXISTS (SELECT 1 FROM customers c WHERE c.id = o.customer_id)
  ORDER BY o.id;
explain: |
  Ссылки на клиентов 7 и 9 никуда не ведут. Заказ 13 без клиента внешний ключ пропустит: проверяется только непустое значение. Пока такие строки есть, `ADD FOREIGN KEY` завершится ошибкой.
variants:
  - prompt: |
      Таблица `products(id, title, price)`. Перед добавлением ограничения `CHECK (price > 0)` выведите `id` товаров, которые его нарушат. Помните, что `CHECK` пропускает `NULL`. Отсортируйте по `id`.
    setup: |
      CREATE TABLE products (id int PRIMARY KEY, title text, price numeric(10, 2));
      INSERT INTO products VALUES (1, 'Чайник', 2500), (2, 'Пробник', 0), (3, 'Купон', -100), (4, 'Скоро', NULL);
    solution: |
      SELECT id FROM products WHERE price <= 0 ORDER BY id;
    explain: |
      Нарушают правило цены 0 и −100. Товар с `NULL` ограничение пропустит, поэтому условие `NOT (price > 0)` здесь равно `price <= 0`, а `NULL` в результат не попадает.
```

::::

::::traps

- **Деньги — `numeric`**, не `double precision`.
- **Момент времени — `timestamptz`**, `timestamp` не знает часового пояса.
- **IDENTITY даёт пропуски** — id не номер по порядку.
- **`UNIQUE` допускает несколько `NULL`**, `CHECK` пропускает `NULL` — от `NULL` защищает только `NOT NULL`.
- **`ON DELETE CASCADE`** — для частей целого; для важных данных — `RESTRICT`.
- **Индекс на внешний ключ** нужно создавать вручную; на `PRIMARY KEY` и `UNIQUE` он создаётся сам.
- **Проверка только в приложении не спасает от гонок** — нужны ограничения в базе.

::::

::::summary

```quiz
id: tables-recall
type: recall
prompt: Какие типы и ограничения PostgreSQL нужно знать при создании таблиц?
answer: |
  **Типы:** `integer`/`bigint`; деньги — `numeric(p, s)` (как decimal), не `double precision`; `text` (не медленнее varchar); `boolean`; `date`; момент — `timestamptz` (UTC), `timestamp` без пояса; `uuid`; `jsonb`.
  **id:** `GENERATED ALWAYS AS IDENTITY` (вместо serial), значения с пропусками; `uuid` — генерируется в приложении, но 16 байт и хуже локальность.
  **DDL:** `CREATE TABLE`, `ALTER TABLE ADD/DROP/ALTER COLUMN`, `DROP TABLE`; в проектах — миграции.
  **Ограничения:** `NOT NULL`, `DEFAULT`, `PRIMARY KEY` (уникален, не NULL, свой индекс, бывает составным), `UNIQUE` (индекс; несколько NULL допустимы, `NULLS NOT DISTINCT`), `CHECK` (NULL проходит), `FOREIGN KEY … REFERENCES` с `ON DELETE RESTRICT/CASCADE/SET NULL`. Индекс на FK — вручную.
  **Зачем:** защита от багов любого клиента и от гонок «проверил — вставил».
  **Middle:** `NOT VALID` + `VALIDATE CONSTRAINT` без долгой блокировки; `DEFERRABLE` — проверка при COMMIT; `EXCLUDE` для пересекающихся интервалов.
```

::::

::::test

```quiz
id: test-ddl
type: choice
part: "Создание таблиц и типы данных"
prompt: Что такое DDL?
options:
  - "Команды описания структуры: CREATE, ALTER, DROP"
  - "Команды выборки данных: SELECT"
  - "Команды управления транзакциями"
  - "Язык хранимых процедур"
answer: 0
explain: |
  DDL (Data Definition Language) описывает таблицы, столбцы и ограничения. Данные меняют командами DML: INSERT, UPDATE, DELETE.
```

```quiz
id: test-money
type: choice
part: "Создание таблиц и типы данных"
prompt: Почему для денег не используют double precision?
options:
  - "Двоичная дробь не хранит десятичные значения вроде 0.1 точно, и при расчётах накапливаются ошибки"
  - "double precision не умеет хранить отрицательные числа"
  - "double precision занимает слишком много места"
  - "В PostgreSQL нет типа double precision"
answer: 0
explain: |
  Для точных десятичных расчётов есть `numeric` — аналог `decimal` в C#.
```

```quiz
id: test-timestamptz
type: choice
part: "Создание таблиц и типы данных"
prompt: Чем timestamptz отличается от timestamp?
options:
  - "timestamptz хранит момент времени в UTC и показывает его в часовом поясе сессии; timestamp хранит дату и время без пояса"
  - "timestamptz хранит только дату"
  - "timestamp точнее до наносекунд"
  - "Ничем"
answer: 0
explain: |
  «10:00» в `timestamp` — неизвестно, по какому времени. `timestamptz` однозначно задаёт момент, поэтому для событий выбирают его.
```

```quiz
id: test-text
type: choice
part: "Создание таблиц и типы данных"
prompt: Что верно про text и varchar(n) в PostgreSQL?
options:
  - "По скорости они одинаковы; varchar(n) нужен, только если длина — правило предметной области"
  - "varchar всегда быстрее text"
  - "text ограничен 255 символами"
  - "text нельзя индексировать"
answer: 0
explain: |
  В PostgreSQL оба типа хранятся одинаково. Ограничение длины — это проверка, а не оптимизация.
```

```quiz
id: test-uuid
type: multi
part: "Создание таблиц и типы данных"
prompt: Какие утверждения о uuid в роли первичного ключа верны?
options:
  - "Его можно сгенерировать в приложении ещё до вставки"
  - "Он не раскрывает, сколько записей в таблице"
  - "Он занимает 16 байт вместо 8 у bigint"
  - "Случайные uuid всегда ускоряют вставку"
answer: [0, 1, 2]
explain: |
  Случайные значения разбросаны по индексу, и вставка обычно медленнее, чем с последовательными id.
```

```quiz
id: test-float-out
type: choice
lang: sql
part: "Создание таблиц и типы данных"
prompt: Что вернёт запрос?
code: |
  SELECT 10.00::numeric(10, 2) / 3 * 3;
options:
  - "9.9999999999999999"
  - "10.00"
  - "10"
  - "Ошибку: numeric нельзя делить"
answer: 0
explain: |
  Даже `numeric` не хранит 1/3 точно: деление даёт конечную дробь, и умножение обратно не возвращает 10. Поэтому в денежных расчётах сначала умножают, потом делят, и явно округляют.
```

```quiz
id: test-pk
type: multi
part: "Ограничения"
prompt: Что верно про PRIMARY KEY?
options:
  - "Значения уникальны"
  - "Значения не могут быть NULL"
  - "PostgreSQL создаёт для него индекс"
  - "У таблицы может быть несколько первичных ключей"
answer: [0, 1, 2]
explain: |
  Первичный ключ у таблицы один, но он может состоять из нескольких столбцов — составной ключ.
```

```quiz
id: test-unique-null
type: choice
part: "Ограничения"
prompt: Можно ли вставить две строки с NULL в столбец с ограничением UNIQUE?
options:
  - "Да: NULL не равен NULL, и повтором это не считается"
  - "Нет, это нарушит уникальность"
  - "Только если таблица пустая"
  - "Нет, UNIQUE запрещает NULL"
answer: 0
explain: |
  Чтобы запретить и это, есть `UNIQUE NULLS NOT DISTINCT` (PostgreSQL 15+) или ограничение `NOT NULL`.
```

```quiz
id: test-fk-insert
type: choice
part: "Ограничения"
prompt: Что произойдёт при вставке заказа с customer_id = 999, если клиента 999 нет, а на столбце есть внешний ключ на customers(id)?
options:
  - "Ошибка нарушения внешнего ключа, строка не вставится"
  - "Строка вставится, а клиент 999 создастся автоматически"
  - "Строка вставится с customer_id = NULL"
  - "Строка вставится без ошибок"
answer: 0
explain: |
  Внешний ключ проверяет, что ссылка ведёт на существующую строку. Значение `NULL` при этом допустимо, если столбец не `NOT NULL`.
```

```quiz
id: test-cascade
type: choice
part: "Ограничения"
prompt: Что делает ON DELETE CASCADE на внешнем ключе orders.customer_id?
options:
  - "При удалении клиента удаляет и все его заказы"
  - "Запрещает удалять клиента, у которого есть заказы"
  - "При удалении клиента ставит в заказах customer_id = NULL"
  - "Удаляет клиента, когда удалены все его заказы"
answer: 0
explain: |
  Каскад удобен для частей целого и опасен для важных данных: одна команда может удалить тысячи строк.
```

```quiz
id: test-check-bug
type: find-bug
lang: sql
part: "Ограничения"
prompt: По правилам скидка обязательна и должна быть от 0 до 100, но в таблицу попадают строки без скидки. В какой строке ошибка?
code: |
  CREATE TABLE coupons (
      id       bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
      code     text NOT NULL UNIQUE,
      discount int CHECK (discount BETWEEN 0 AND 100)
  );
answer: 4
explain: |
  `CHECK` пропускает `NULL`: условие для него «неизвестно», а не ложно. Нужно добавить `NOT NULL`: `discount int NOT NULL CHECK (…)`.
```

```quiz
id: test-not-valid
type: choice
part: "Ограничения"
level: middle
prompt: Как добавить внешний ключ к таблице на сотни миллионов строк, не блокируя запись надолго?
options:
  - "ADD CONSTRAINT … NOT VALID, затем отдельно VALIDATE CONSTRAINT"
  - "Временно удалить все строки"
  - "Обычный ADD CONSTRAINT ночью — блокировки нет"
  - "Это невозможно"
answer: 0
explain: |
  `NOT VALID` сразу проверяет только новые строки. `VALIDATE` проверяет старые, не мешая вставкам и изменениям.
```

```quiz
id: test-exclude
type: choice
part: "Ограничения"
level: middle
prompt: Каким ограничением запретить пересекающиеся по времени бронирования одной переговорной?
options:
  - "EXCLUDE USING gist с проверкой равенства комнаты и пересечения интервалов"
  - "UNIQUE (room_id, start_time)"
  - "CHECK (start_time < end_time)"
  - "FOREIGN KEY на таблицу комнат"
answer: 0
explain: |
  `UNIQUE` ловит только точные совпадения. `EXCLUDE` проверяет произвольный оператор между строками, например `&&` — пересечение интервалов.
```

::::
