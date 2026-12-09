---
id: pg.advanced.functions
title: Представления, функции и триггеры
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 2
requires: [pg.advanced.jsonb]
quickCheck: [view-storage, function-vs-procedure, trigger-timing, trigger-risk]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-repeat
type: choice
prompt: Один и тот же запрос с тремя JOIN и фильтром «активные клиенты» копируется в десяток отчётов. Как убрать повторение средствами базы?
options:
  - "Сохранить запрос как представление (VIEW) и обращаться к нему как к таблице"
  - "Создать копию данных в новой таблице"
  - "Добавить индекс"
  - "Никак, только копировать"
answer: 0
explain: |
  Представление — именованный запрос. Его используют в `FROM`, как таблицу, а логика хранится в одном месте.
```

::::

::::part Представления

### VIEW

**Представление** — сохранённый под именем запрос:

```sql
CREATE VIEW active_customers AS
SELECT c.id, c.name, c.city
FROM customers c
WHERE c.deleted_at IS NULL;

SELECT * FROM active_customers WHERE city = 'Казань';
```

Данных представление **не хранит**: при каждом обращении PostgreSQL подставляет его запрос внутрь вашего и оптимизирует целиком, поэтому условие `city = 'Казань'` может использовать индекс таблицы.

Зачем:

- **спрятать сложность** — длинные соединения пишутся один раз;
- **единое правило** — «активный клиент» определён в одном месте;
- **ограничить доступ** — дать роли права на представление без нужных столбцов, но не на таблицу.

Простое представление по одной таблице (без группировок, `DISTINCT`, соединений) можно даже **изменять**: `UPDATE active_customers SET …` изменит строки таблицы. `WITH CHECK OPTION` запрещает изменения, после которых строка выпала бы из представления.

### MATERIALIZED VIEW

**Материализованное** представление **хранит** результат запроса, как таблица:

```sql
CREATE MATERIALIZED VIEW sales_by_month AS
SELECT date_trunc('month', created_at) AS month, SUM(total) AS revenue
FROM orders
GROUP BY 1;

REFRESH MATERIALIZED VIEW sales_by_month;
```

Читается мгновенно, на него можно создавать индексы. Но данные устаревают до следующего `REFRESH`, а обычный `REFRESH` блокирует чтение представления, пока идёт пересчёт. `REFRESH … CONCURRENTLY` не блокирует чтение, но требует уникального индекса на представлении.

```quiz
id: view-storage
type: choice
prompt: Чем обычное представление отличается от материализованного?
options:
  - "Обычное хранит только текст запроса и выполняет его при каждом обращении; материализованное хранит результат и обновляется через REFRESH"
  - "Обычное хранит данные, материализованное — только запрос"
  - "Материализованное всегда показывает актуальные данные"
  - "Ничем, кроме названия"
answer: 0
explain: |
  Обычное представление всегда актуально, но каждый раз выполняется. Материализованное читается быстро, но устаревает до `REFRESH`.
variants:
  - prompt: Отчёт по продажам за год строится 40 секунд, а смотрят его сотни раз в день. Данные достаточно обновлять раз в час. Что подойдёт?
    options:
      - "Материализованное представление с REFRESH раз в час"
      - "Обычное представление"
      - "Индекс по всем столбцам"
      - "Выполнять запрос при каждом открытии"
    answer: 0
    explain: |
      Результат считается раз в час и хранится. Сотни просмотров читают готовые строки.
```

```quiz
id: view-out
type: output
lang: sql
prompt: Что вернёт последний запрос? Введите число.
code: |
  CREATE TABLE t (x int);
  INSERT INTO t VALUES (1), (2);
  CREATE VIEW v AS SELECT x FROM t;
  CREATE MATERIALIZED VIEW mv AS SELECT x FROM t;
  INSERT INTO t VALUES (3);
  SELECT (SELECT COUNT(*) FROM v) * 10 + (SELECT COUNT(*) FROM mv);
answer: "32"
explain: |
  Обычное представление видит все 3 строки таблицы. Материализованное хранит результат на момент создания — 2 строки, до `REFRESH`.
```

::::

::::part Функции и процедуры

### Функция

**Функция** — именованный код, который выполняется в базе и возвращает значение. Простейшие пишут на SQL, сложные — на **PL/pgSQL** (язык с переменными, `IF`, циклами):

```sql
CREATE FUNCTION order_total(p_order_id bigint) RETURNS numeric
LANGUAGE sql STABLE
AS $$
    SELECT COALESCE(SUM(price * qty), 0)
    FROM order_items
    WHERE order_id = p_order_id;
$$;

SELECT id, order_total(id) FROM orders;
```

`$$ … $$` — строка в долларовых кавычках, чтобы внутри не экранировать одинарные кавычки.

Функция может вернуть и набор строк: `RETURNS TABLE (id bigint, name text)` — тогда её вызывают в `FROM`, как таблицу.

**Метки изменчивости** подсказывают планировщику, как с функцией обращаться:

- `IMMUTABLE` — результат зависит только от аргументов (`lower`, арифметика). Только такие функции можно использовать в индексе по выражению;
- `STABLE` — в пределах одного запроса результат не меняется, может читать таблицы;
- `VOLATILE` (по умолчанию) — может меняться при каждом вызове (`random()`) или изменять данные.

### Процедура

**Процедура** (`CREATE PROCEDURE`, вызов `CALL`) не возвращает значение, зато внутри неё можно выполнять `COMMIT` и `ROLLBACK` — например, обрабатывать миллион строк пачками, фиксируя каждую. Функция всегда работает внутри транзакции вызвавшего её запроса.

### Логика в базе или в приложении

Аргументы «за»: меньше сетевых обменов, данные не покидают сервер, правило действует для всех клиентов. Аргументы «против»: логику сложнее тестировать, версионировать и отлаживать, она размазывается между двумя местами, а сервер базы масштабировать дороже, чем серверы приложения. В типичном .NET-проекте бизнес-логику держат в приложении, а в базе — ограничения и редкие точечные функции.

```quiz
id: function-vs-procedure
type: choice
prompt: Чем процедура (CREATE PROCEDURE) отличается от функции в PostgreSQL?
options:
  - "Процедуру вызывают через CALL, она не возвращает значение и может выполнять COMMIT внутри"
  - "Процедура работает быстрее функции"
  - "Процедура может возвращать таблицу, функция — нет"
  - "Ничем"
answer: 0
explain: |
  Функция выполняется внутри транзакции вызвавшего запроса и не может её зафиксировать. Процедура управляет транзакциями сама.
variants:
  - prompt: Какую метку изменчивости должна иметь функция, чтобы её можно было использовать в индексе по выражению?
    options:
      - "IMMUTABLE"
      - "STABLE"
      - "VOLATILE"
      - "Любую"
    answer: 0
    explain: |
      Индекс хранит вычисленные значения. Если результат функции может измениться при тех же аргументах, индекс окажется неверным.
```

```quiz
id: function-out
type: output
lang: sql
prompt: Что вернёт последний запрос? Введите число.
code: |
  CREATE FUNCTION with_vat(price numeric) RETURNS numeric
  LANGUAGE sql IMMUTABLE
  AS $$ SELECT round(price * 1.2, 2) $$;
  SELECT (with_vat(100) + with_vat(50))::int;
answer: "180"
explain: |
  Функция вызывается как встроенная: 100 · 1.2 = 120 и 50 · 1.2 = 60, вместе 180. Метка `IMMUTABLE` верна: результат зависит только от аргумента.
```

::::

::::part Триггеры

### Что такое триггер

**Триггер** — функция, которую база вызывает сама при `INSERT`, `UPDATE`, `DELETE` (или `TRUNCATE`) над таблицей. Сначала пишут функцию с `RETURNS trigger`, потом привязывают её:

```sql
CREATE FUNCTION set_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;

CREATE TRIGGER orders_updated_at
BEFORE UPDATE ON orders
FOR EACH ROW EXECUTE FUNCTION set_updated_at();
```

Внутри функции доступны:

- `NEW` — новая версия строки (в `INSERT` и `UPDATE`);
- `OLD` — старая версия (в `UPDATE` и `DELETE`);
- `TG_OP` — какая операция: `'INSERT'`, `'UPDATE'`, `'DELETE'`.

### BEFORE и AFTER

- **`BEFORE`** — до изменения строки. Можно **поправить** `NEW` (проставить дату, нормализовать email) или **отменить** изменение строки, вернув `NULL`.
- **`AFTER`** — после изменения. Строку уже не поправить; используют для побочных действий: запись в журнал аудита, обновление счётчика в другой таблице. Возвращаемое значение игнорируется.

`FOR EACH ROW` вызывает функцию для каждой строки, `FOR EACH STATEMENT` — один раз на команду.

### Зачем и чем опасны

Применения: `updated_at`, журнал аудита изменений, поддержка денормализованных счётчиков, сложные проверки, которые не выразить `CHECK`.

Опасности:

- **невидимая логика** — разработчик смотрит на `INSERT` в коде и не знает, что ещё произойдёт;
- **производительность** — массовый `UPDATE` миллиона строк вызовет триггер миллион раз;
- **цепочки** — триггер меняет таблицу, на которой свой триггер, и так далее.

Поэтому триггеры держат простыми и документируют.

```quiz
id: trigger-timing
type: choice
prompt: Триггер должен проставлять updated_at = now() в изменяемой строке. Какой триггер нужен?
options:
  - "BEFORE UPDATE … FOR EACH ROW, изменяющий NEW.updated_at и возвращающий NEW"
  - "AFTER UPDATE … FOR EACH ROW, изменяющий NEW.updated_at"
  - "BEFORE UPDATE … FOR EACH STATEMENT"
  - "AFTER DELETE"
answer: 0
explain: |
  Изменить строку до записи можно только в триггере `BEFORE` уровня строки. В `AFTER` строка уже записана, и изменения `NEW` ни на что не влияют.
variants:
  - prompt: При каждом изменении заказа нужно добавлять запись в таблицу аудита order_history. Какой триггер подходит?
    options:
      - "AFTER INSERT OR UPDATE OR DELETE … FOR EACH ROW"
      - "BEFORE TRUNCATE"
      - "BEFORE SELECT"
      - "Триггер тут не подходит"
    answer: 0
    explain: |
      Аудит — побочное действие после того, как изменение состоялось. `AFTER`-триггер видит и `OLD`, и `NEW`.
```

```quiz
id: trigger-risk
type: choice
prompt: Какой главный недостаток бизнес-логики в триггерах?
options:
  - "Она невидима из кода приложения: INSERT в коде неявно делает что-то ещё"
  - "Триггеры не работают в транзакциях"
  - "Триггеры выполняются асинхронно и могут потеряться"
  - "Триггеры нельзя удалить"
answer: 0
explain: |
  Триггер выполняется в той же транзакции и надёжно, но о нём легко не знать. Это усложняет отладку и сопровождение.
```

```quiz
id: trigger-out
type: output
lang: sql
prompt: Что вернёт последний запрос? Введите email.
code: |
  CREATE TABLE users (email text);
  CREATE FUNCTION norm() RETURNS trigger LANGUAGE plpgsql AS $$
  BEGIN
      NEW.email := lower(trim(NEW.email));
      RETURN NEW;
  END $$;
  CREATE TRIGGER users_norm BEFORE INSERT ON users
      FOR EACH ROW EXECUTE FUNCTION norm();
  INSERT INTO users VALUES ('  Anna@Mail.RU ');
  SELECT email FROM users;
answer: "anna@mail.ru"
explain: |
  `BEFORE`-триггер поправил `NEW` до записи: обрезал пробелы и перевёл в нижний регистр.
```

:::level middle

### Триггер и конкурентность

Триггер, обновляющий счётчик в «родительской» строке (`posts.comments_count`), блокирует эту строку — частые комментарии к популярной записи выстроятся в очередь. Триггер выполняется в транзакции вызвавшей команды: если она откатится, откатятся и действия триггера.

### Отложенные триггеры и события

`CREATE CONSTRAINT TRIGGER … DEFERRABLE INITIALLY DEFERRED` переносит проверку на `COMMIT`. Для отправки событий наружу из триггера используют `pg_notify` — уведомление дойдёт до слушателей только после `COMMIT`. Но для надёжной интеграции с другими сервисами чаще пишут событие в таблицу (outbox) в той же транзакции, а отдельный процесс её читает.

```quiz
id: trigger-rollback
type: choice
level: middle
prompt: AFTER-триггер записал строку в журнал аудита, а потом транзакция, выполнившая UPDATE, откатилась. Что с записью аудита?
options:
  - "Тоже откатится: триггер выполняется в той же транзакции"
  - "Останется в журнале"
  - "Останется, но с пометкой «отменено»"
  - "Зависит от уровня изоляции"
answer: 0
explain: |
  Действия триггера — часть транзакции команды. Это и плюс (аудит согласован с данными), и ограничение (нельзя записать попытку изменения, которая откатилась).
```

:::

::::

::::practice

```quiz
id: trigger-task
type: sql
prompt: |
  Таблицы `posts(id, comments_count)` и `comments(id, post_id)`. Напишите функцию на PL/pgSQL и `AFTER INSERT`-триггер `FOR EACH ROW` на `comments`, который увеличивает `posts.comments_count` у записи `NEW.post_id`. Затем вставьте комментарии `(1, 1), (2, 1), (3, 2)` и выведите `id` и `comments_count` всех записей, отсортированные по `id`.
setup: |
  CREATE TABLE posts (id int PRIMARY KEY, comments_count int NOT NULL DEFAULT 0);
  CREATE TABLE comments (id int PRIMARY KEY, post_id int NOT NULL REFERENCES posts(id));
  INSERT INTO posts VALUES (1, 0), (2, 0), (3, 0);
solution: |
  CREATE FUNCTION bump_comments() RETURNS trigger LANGUAGE plpgsql AS $$
  BEGIN
      UPDATE posts SET comments_count = comments_count + 1 WHERE id = NEW.post_id;
      RETURN NULL;
  END;
  $$;

  CREATE TRIGGER comments_bump AFTER INSERT ON comments
      FOR EACH ROW EXECUTE FUNCTION bump_comments();

  INSERT INTO comments VALUES (1, 1), (2, 1), (3, 2);

  SELECT id, comments_count FROM posts ORDER BY id;
explain: |
  Триггер уровня строки срабатывает трижды — по разу на комментарий. В `AFTER`-триггере возвращаемое значение не важно, поэтому `RETURN NULL`. Удаление комментариев счётчик не уменьшит — для этого нужен ещё `AFTER DELETE` с `OLD.post_id`.
variants:
  - prompt: |
      Таблица `products(id, title, price)` и журнал `price_log(product_id, old_price, new_price)`. Напишите функцию на PL/pgSQL и `AFTER UPDATE`-триггер `FOR EACH ROW` на `products`, который пишет в журнал старую и новую цену — **только если цена изменилась** (`OLD.price IS DISTINCT FROM NEW.price`). Затем выполните `UPDATE products SET price = price * 1.1 WHERE id IN (1, 2)` и `UPDATE products SET title = 'Тостер 2' WHERE id = 3` и выведите всё содержимое журнала, отсортированное по `product_id`.
    setup: |
      CREATE TABLE products (id int PRIMARY KEY, title text NOT NULL, price numeric(10, 2) NOT NULL);
      CREATE TABLE price_log (product_id int, old_price numeric(10, 2), new_price numeric(10, 2));
      INSERT INTO products VALUES (1, 'Чайник', 2000), (2, 'Утюг', 3000), (3, 'Тостер', 2500);
    solution: |
      CREATE FUNCTION log_price() RETURNS trigger LANGUAGE plpgsql AS $$
      BEGIN
          IF OLD.price IS DISTINCT FROM NEW.price THEN
              INSERT INTO price_log VALUES (NEW.id, OLD.price, NEW.price);
          END IF;
          RETURN NULL;
      END;
      $$;

      CREATE TRIGGER products_price_log AFTER UPDATE ON products
          FOR EACH ROW EXECUTE FUNCTION log_price();

      UPDATE products SET price = price * 1.1 WHERE id IN (1, 2);
      UPDATE products SET title = 'Тостер 2' WHERE id = 3;

      SELECT * FROM price_log ORDER BY product_id;
    explain: |
      Переименование тостера тоже вызвало триггер, но цена не изменилась, и запись в журнал не попала. `IS DISTINCT FROM` правильно сравнивает и `NULL`, в отличие от `<>`.
```

```quiz
id: view-task
type: sql
prompt: |
  Таблицы `customers(id, name, deleted_at)` и `orders(id, customer_id, total)`. Создайте представление `customer_totals` со столбцами `name` и `revenue` — сумма заказов каждого **неудалённого** клиента (`deleted_at IS NULL`); клиенты без заказов получают 0. Затем выберите из представления клиентов с выручкой больше 500, отсортированных по имени.
setup: |
  CREATE TABLE customers (id int PRIMARY KEY, name text NOT NULL, deleted_at timestamptz);
  CREATE TABLE orders (id int PRIMARY KEY, customer_id int REFERENCES customers(id), total numeric(10, 2) NOT NULL);
  INSERT INTO customers VALUES (1, 'Анна', NULL), (2, 'Борис', '2026-01-10'), (3, 'Вера', NULL), (4, 'Глеб', NULL);
  INSERT INTO orders VALUES (10, 1, 400), (11, 1, 300), (12, 2, 900), (13, 3, 200), (14, 3, 250);
solution: |
  CREATE VIEW customer_totals AS
  SELECT c.name, COALESCE(SUM(o.total), 0) AS revenue
  FROM customers c
  LEFT JOIN orders o ON o.customer_id = c.id
  WHERE c.deleted_at IS NULL
  GROUP BY c.id, c.name;

  SELECT name, revenue FROM customer_totals WHERE revenue > 500 ORDER BY name;
explain: |
  Представление не хранит данных: условие `revenue > 500` применяется к результату его запроса при каждом обращении. Борис удалён, поэтому его 900 не учитываются; у Веры 450, у Глеба 0.
variants:
  - prompt: |
      Таблицы `customers(id, name, deleted_at)` и `orders(id, customer_id, total)`. Создайте SQL-функцию `customer_revenue(p_id int) RETURNS numeric`, которая возвращает сумму заказов клиента (0, если заказов нет). Затем выведите имя и результат функции для всех **неудалённых** клиентов, отсортированные по имени.
    solution: |
      CREATE FUNCTION customer_revenue(p_id int) RETURNS numeric
      LANGUAGE sql STABLE
      AS $$
          SELECT COALESCE(SUM(total), 0) FROM orders WHERE customer_id = p_id;
      $$;

      SELECT name, customer_revenue(id)
      FROM customers
      WHERE deleted_at IS NULL
      ORDER BY name;
    explain: |
      Функция читает таблицу, но в пределах запроса результат не меняется — отсюда `STABLE`. Учтите: вызов в `SELECT` выполняет подзапрос для каждой строки — для больших выборок соединение с группировкой обычно быстрее.
```

::::

::::traps

- **Обычное представление данных не хранит** — запрос подставляется при каждом обращении.
- **Материализованное устаревает** до `REFRESH`; `CONCURRENTLY` требует уникального индекса.
- **В индексе по выражению — только `IMMUTABLE`-функции.**
- **`COMMIT` внутри — только в процедуре** (`CALL`), не в функции.
- **Изменить строку можно только в `BEFORE`-триггере** уровня строки; `AFTER` — для побочных действий.
- **Триггер — в той же транзакции**: откат отменяет и его действия.
- **Триггеры невидимы из кода** и вызываются на каждую строку массовых операций.

::::

::::summary

```quiz
id: functions-recall
type: recall
prompt: Что такое представления, функции, процедуры и триггеры в PostgreSQL?
answer: |
  **VIEW:** именованный запрос без данных, подставляется и оптимизируется вместе с внешним запросом; прячет сложность, задаёт единое правило, ограничивает доступ; простое — изменяемое (`WITH CHECK OPTION`).
  **MATERIALIZED VIEW:** хранит результат, индексы, `REFRESH` (блокирует чтение) / `REFRESH CONCURRENTLY` (нужен уникальный индекс).
  **Функции:** `CREATE FUNCTION … RETURNS … LANGUAGE sql|plpgsql AS $$…$$`; `RETURNS TABLE` — вызов в FROM; `IMMUTABLE` (можно в индексе) / `STABLE` / `VOLATILE` (по умолчанию). Выполняются в транзакции вызывающего.
  **Процедуры:** `CREATE PROCEDURE`, `CALL`, без результата, могут `COMMIT` внутри.
  **Триггеры:** функция `RETURNS trigger` + `CREATE TRIGGER BEFORE|AFTER INSERT|UPDATE|DELETE … FOR EACH ROW|STATEMENT EXECUTE FUNCTION`; `NEW`, `OLD`, `TG_OP`; BEFORE — поправить NEW или отменить (NULL), AFTER — аудит, счётчики. Минусы: невидимая логика, цена на каждую строку, цепочки.
  **Middle:** триггер-счётчик — горячая строка; действия триггера откатываются с транзакцией; `pg_notify` после COMMIT; outbox вместо отправки наружу.
```

::::

::::test

```quiz
id: test-view-index
type: choice
part: "Представления"
prompt: Может ли запрос SELECT * FROM active_customers WHERE id = 5 использовать индекс таблицы customers, если active_customers — обычное представление?
options:
  - "Да: запрос представления подставляется во внешний и оптимизируется целиком"
  - "Нет: представление всегда читается полностью"
  - "Только если создать индекс на самом представлении"
  - "Нет, представления не поддерживают WHERE"
answer: 0
explain: |
  Для планировщика обычное представление — просто часть запроса. Индексы создаются только на таблицах и материализованных представлениях.
```

```quiz
id: test-view-security
type: choice
part: "Представления"
prompt: Как дать аналитикам доступ к клиентам без столбцов email и phone?
options:
  - "Создать представление без этих столбцов и выдать права только на него"
  - "Удалить столбцы из таблицы"
  - "Создать материализованное представление и не обновлять его"
  - "Это невозможно в PostgreSQL"
answer: 0
explain: |
  Права выдаются на представление отдельно от таблицы, и пользователь видит только то, что возвращает его запрос.
```

```quiz
id: test-refresh
type: choice
part: "Представления"
prompt: Что нужно для REFRESH MATERIALIZED VIEW CONCURRENTLY?
options:
  - "Уникальный индекс на материализованном представлении"
  - "Уровень изоляции Serializable"
  - "Отсутствие индексов"
  - "Ничего, это работает всегда"
answer: 0
explain: |
  По уникальному индексу PostgreSQL сравнивает старый и новый результат и меняет только отличия, не блокируя чтение.
```

```quiz
id: test-dollar
type: choice
part: "Функции и процедуры"
prompt: Зачем тело функции пишут в $$ … $$?
options:
  - "Это строка, внутри которой не нужно экранировать одинарные кавычки"
  - "Так обозначают PL/pgSQL"
  - "Это комментарий"
  - "Так функция выполняется быстрее"
answer: 0
explain: |
  Тело функции — строковая константа. Долларовые кавычки избавляют от удвоения каждой `'` внутри кода.
```

```quiz
id: test-volatile
type: choice
part: "Функции и процедуры"
prompt: Какая метка изменчивости ставится функции по умолчанию?
options:
  - "VOLATILE"
  - "IMMUTABLE"
  - "STABLE"
  - "Никакая, её нужно указать обязательно"
answer: 0
explain: |
  `VOLATILE` — самая осторожная: планировщик вызывает функцию каждый раз и ничего не кеширует.
```

```quiz
id: test-returns-table
type: choice
part: "Функции и процедуры"
prompt: Как вызвать функцию, объявленную с RETURNS TABLE (id bigint, name text)?
options:
  - "В FROM, как таблицу: SELECT * FROM my_func(…)"
  - "Только через CALL"
  - "Только в WHERE"
  - "Такие функции нельзя вызвать из SQL"
answer: 0
explain: |
  Функция, возвращающая набор строк, используется как источник данных — её можно соединять и фильтровать.
```

```quiz
id: test-logic-place
type: multi
part: "Функции и процедуры"
prompt: Какие доводы приводят ПРОТИВ размещения бизнес-логики в функциях базы?
options:
  - "Её сложнее тестировать и отлаживать"
  - "Логика размазывается между приложением и базой"
  - "Сервер базы масштабировать дороже, чем серверы приложения"
  - "Функции базы не могут читать таблицы"
answer: [0, 1, 2]
explain: |
  Функции прекрасно читают таблицы — именно поэтому иногда их используют, чтобы не гонять данные по сети.
```

```quiz
id: test-new-old
type: choice
part: "Триггеры"
prompt: Что доступно в функции триггера при DELETE?
options:
  - "OLD — удаляемая строка"
  - "NEW — удаляемая строка"
  - "И OLD, и NEW с одинаковыми значениями"
  - "Ни OLD, ни NEW"
answer: 0
explain: |
  `NEW` есть в `INSERT` и `UPDATE`, `OLD` — в `UPDATE` и `DELETE`.
```

```quiz
id: test-before-null
type: choice
part: "Триггеры"
prompt: Что произойдёт, если BEFORE INSERT … FOR EACH ROW триггер вернёт NULL?
options:
  - "Вставка этой строки будет тихо пропущена"
  - "Строка вставится со всеми значениями NULL"
  - "Команда завершится ошибкой"
  - "Ничего, возвращаемое значение игнорируется"
answer: 0
explain: |
  `BEFORE`-триггер уровня строки может отменить изменение строки, вернув `NULL`. В `AFTER`-триггере возвращаемое значение действительно игнорируется.
```

```quiz
id: test-trigger-bug
type: find-bug
lang: sql
part: "Триггеры"
prompt: Триггер должен проставлять updated_at при изменении заказа, но столбец не меняется. В какой строке ошибка?
code: |
  CREATE FUNCTION touch() RETURNS trigger LANGUAGE plpgsql AS $$
  BEGIN
      NEW.updated_at := now();
      RETURN NEW;
  END $$;
  CREATE TRIGGER orders_touch AFTER UPDATE ON orders
      FOR EACH ROW EXECUTE FUNCTION touch();
answer: 6
explain: |
  В `AFTER`-триггере строка уже записана, и изменение `NEW` ни на что не влияет. Нужно `BEFORE UPDATE`.
```

```quiz
id: test-trigger-tx
type: choice
part: "Триггеры"
level: middle
prompt: Почему триггер, увеличивающий posts.comments_count, может стать узким местом?
options:
  - "Все вставки комментариев к одной популярной записи ждут блокировку её строки"
  - "Триггеры выполняются в отдельном потоке и теряются"
  - "Триггер блокирует всю таблицу comments"
  - "Триггер выполняется после COMMIT"
answer: 0
explain: |
  `UPDATE` строки записи блокирует её до конца транзакции. Параллельные вставки комментариев к ней выстраиваются в очередь.
```

```quiz
id: test-notify
type: choice
part: "Триггеры"
level: middle
prompt: Когда слушатели получат уведомление pg_notify, отправленное из триггера?
options:
  - "Только после COMMIT транзакции; при откате — никогда"
  - "Сразу при вызове pg_notify"
  - "Через минуту"
  - "Даже если транзакция откатится"
answer: 0
explain: |
  Уведомления доставляются вместе с фиксацией транзакции. Поэтому слушатели не узнают об изменениях, которые откатились.
```

::::
