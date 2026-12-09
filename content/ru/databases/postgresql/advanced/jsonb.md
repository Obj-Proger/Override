---
id: pg.advanced.jsonb
title: JSONB
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 1
requires: [pg.transactions.locks]
quickCheck: [arrow-operators, contains, text-compare, jsonb-vs-columns]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-attrs
type: choice
prompt: У ноутбуков есть «диагональ» и «процессор», у чайников — «объём» и «мощность». Как хранить такие разные характеристики товаров?
options:
  - "Общие поля — столбцами, разные характеристики — в одном столбце jsonb"
  - "Завести столбцы под все характеристики всех категорий"
  - "Отдельную таблицу на каждую категорию товаров"
  - "Склеить характеристики в одну строку text"
answer: 0
explain: |
  `jsonb` хранит документ произвольной структуры, при этом по нему можно искать и строить индексы.
```

::::

::::part Тип jsonb и операторы

### json и jsonb

В PostgreSQL два типа для JSON:

- `json` — хранит **текст** как есть: с пробелами, порядком ключей и повторами. При каждом обращении текст разбирается заново.
- `jsonb` — хранит **разобранный двоичный** документ: без лишних пробелов, ключи упорядочены, из повторяющихся ключей остаётся последний. Чтение быстрее, есть операторы поиска и индексы.

Почти всегда выбирают **`jsonb`**. `json` нужен, только если важно сохранить исходный текст в точности.

```sql
CREATE TABLE products (
    id    bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title text NOT NULL,
    attrs jsonb NOT NULL DEFAULT '{}'
);
INSERT INTO products (title, attrs)
VALUES ('Ноутбук', '{"screen": 15.6, "cpu": "i5", "tags": ["work", "light"]}');
```

### Достать значение

| Оператор | Что возвращает | Пример |
|---|---|---|
| `->` | значение как **jsonb** | `attrs -> 'cpu'` → `"i5"` (с кавычками) |
| `->>` | значение как **text** | `attrs ->> 'cpu'` → `i5` |
| `#>` / `#>>` | по пути, jsonb / text | `attrs #>> '{tags,0}'` → `work` |

Для массива вместо ключа пишут номер элемента **с нуля**: `attrs -> 'tags' -> 1` → `"light"`.

Цепочки работают как обращение к вложенным объектам в C#: `doc -> 'address' ->> 'city'`. Нет ключа — результат `NULL`, ошибки не будет.

### Сравнивать — после приведения типа

`->>` всегда даёт **текст**, а текст сравнивается посимвольно: `'10' > '9'` — ложь, потому что `'1'` меньше `'9'`. Для чисел и дат значение приводят:

```sql
WHERE (attrs ->> 'screen')::numeric >= 15
```

### Изменить документ

- `||` — объединить объекты, ключи справа побеждают: `attrs || '{"color": "black"}'`;
- `-` — удалить ключ: `attrs - 'color'`;
- `jsonb_set(attrs, '{cpu}', '"i7"')` — заменить значение по пути.

```sql
UPDATE products SET attrs = attrs || '{"color": "black"}' WHERE id = 1;
```

Изменение одного ключа всё равно переписывает **весь документ** — новую версию строки целиком.

```quiz
id: arrow-operators
type: choice
prompt: Чем attrs -> 'cpu' отличается от attrs ->> 'cpu'?
options:
  - "-> возвращает jsonb (строка в кавычках), ->> — обычный text"
  - "-> ищет по ключу, ->> — по индексу массива"
  - "->> работает только с вложенными объектами"
  - "Ничем"
answer: 0
explain: |
  Для сравнения со строкой, вывода и приведения к числу нужен текст — `->>`. Для дальнейшего спуска по документу — `->`.
variants:
  - prompt: Как получить название города из документа {"address":{"city":"Казань"}} в столбце data как text?
    options:
      - "data -> 'address' ->> 'city'"
      - "data ->> 'address' ->> 'city'"
      - "data -> 'city'"
      - "data.address.city"
    answer: 0
    explain: |
      На промежуточных шагах нужен jsonb (`->`), чтобы спускаться дальше. Последний шаг `->>` превращает значение в текст.
```

```quiz
id: text-compare
type: output
lang: sql
prompt: Что вернёт запрос? Введите два значения через пробел.
code: |
  WITH p(attrs) AS (VALUES ('{"price": 10}'::jsonb))
  SELECT attrs ->> 'price' > '9',
         (attrs ->> 'price')::int > 9
  FROM p;
answer: "false true"
explain: |
  `->>` возвращает текст, а строки сравниваются посимвольно: '1' меньше '9'. После приведения к числу сравнение верное.
```

```quiz
id: array-index
type: output
lang: sql
prompt: Что вернёт запрос? Введите значение.
code: |
  SELECT '{"tags": ["sql", "pg", "db"]}'::jsonb -> 'tags' ->> 1;
answer: "pg"
explain: |
  Элементы массива JSON нумеруются с нуля, как в C#.
```

::::

::::part Поиск и индексы

### Содержит ли документ

Оператор **`@>`** проверяет, что документ слева **содержит** документ справа:

```sql
WHERE attrs @> '{"cpu": "i5"}'                 -- есть ключ cpu со значением "i5"
WHERE attrs @> '{"tags": ["light"]}'           -- в массиве tags есть "light"
```

Оператор **`?`** проверяет наличие ключа верхнего уровня: `attrs ? 'color'`. Есть и `?|` (любой из ключей) и `?&` (все ключи).

### GIN-индекс

Обычный B-tree по `jsonb` бесполезен для поиска внутри документа. Нужен **GIN** — он запоминает для каждого ключа и значения, в каких строках оно встречается:

```sql
CREATE INDEX products_attrs_idx ON products USING gin (attrs);
```

Он ускоряет `@>`, `?`, `?|`, `?&`. Важно: условие `attrs ->> 'cpu' = 'i5'` этот индекс **не использует** — это сравнение текста, полученного функцией. Для поиска по документу пишут `@>`.

Если по одному ключу ищут постоянно, можно сделать обычный индекс по выражению:

```sql
CREATE INDEX ON products ((attrs ->> 'cpu'));
```

### Развернуть документ в строки

- `jsonb_array_elements(массив)` / `jsonb_array_elements_text` — элемент массива на строку;
- `jsonb_each(объект)` / `jsonb_each_text` — пара ключ-значение на строку;
- `jsonb_build_object('id', id, 'title', title)` — собрать объект;
- `jsonb_agg(выражение)` — собрать массив из строк группы, как `string_agg` для JSON.

```sql
SELECT p.title, tag
FROM products p, jsonb_array_elements_text(p.attrs -> 'tags') AS tag;
```

Функция в `FROM` вызывается для каждой строки `products` — это неявный `LATERAL`.

```quiz
id: contains
type: choice
prompt: Как найти товары, у которых в массиве attrs.tags есть "sale", чтобы работал GIN-индекс по attrs?
options:
  - "WHERE attrs @> '{\"tags\": [\"sale\"]}'"
  - "WHERE attrs ->> 'tags' LIKE '%sale%'"
  - "WHERE attrs -> 'tags' = '\"sale\"'"
  - "WHERE attrs ? 'sale'"
answer: 0
explain: |
  `@>` проверяет вхождение подмассива и использует GIN. `LIKE` по тексту массива ненадёжен и без индекса. `?` ищет ключи и строки верхнего уровня, а не элементы вложенного массива.
variants:
  - prompt: Какое условие ускорит GIN-индекс, созданный как USING gin (attrs)?
    options:
      - "attrs @> '{\"cpu\": \"i5\"}'"
      - "attrs ->> 'cpu' = 'i5'"
      - "(attrs ->> 'screen')::numeric > 15"
      - "length(attrs::text) > 100"
    answer: 0
    explain: |
      GIN по jsonb работает с операторами `@>`, `?`, `?|`, `?&`. Сравнение текста, извлечённого `->>`, — это выражение, для него нужен отдельный индекс по выражению.
```

```quiz
id: has-key
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH p(attrs) AS (VALUES
      ('{"color": "red"}'::jsonb),
      ('{"color": null}'::jsonb),
      ('{"size": 42}'::jsonb)
  )
  SELECT COUNT(*) FROM p WHERE attrs ? 'color';
answer: "2"
explain: |
  `?` проверяет наличие ключа, а не значение: ключ `color` со значением `null` тоже есть.
```

```quiz
id: unnest-tags
type: output
lang: sql
prompt: Что вернёт запрос? Введите число.
code: |
  WITH p(id, attrs) AS (VALUES
      (1, '{"tags": ["a", "b"]}'::jsonb),
      (2, '{"tags": ["b", "c", "d"]}'::jsonb),
      (3, '{"tags": []}'::jsonb)
  )
  SELECT COUNT(*) FROM p, jsonb_array_elements_text(p.attrs -> 'tags') AS tag;
answer: "5"
explain: |
  Каждый элемент массива становится отдельной строкой: 2 + 3 + 0. Товар с пустым массивом пропадает, как при внутреннем соединении.
```

::::

::::part Когда jsonb уместен

### Хорошие случаи

- **Переменные атрибуты**: характеристики товаров разных категорий, настройки пользователя.
- **Внешние данные как есть**: ответ стороннего API, webhook, журнал событий — сохранить целиком, разбирать потом.
- **Документы, которые читают и пишут целиком**: черновик формы, конфигурация.

### Плохие случаи

- **Связи между сущностями**: внутри документа нельзя поставить внешний ключ на другую таблицу.
- **Поля, по которым постоянно фильтруют, сортируют и считают**: столбец с типом даёт `NOT NULL`, `CHECK`, точную статистику для планировщика и компактное хранение.
- **Часто меняющиеся мелкие поля в большом документе**: каждое изменение переписывает весь документ.

Правило: то, что известно заранее и важно для запросов, — **столбцы**; переменная часть — `jsonb`. Ограничения внутри документа можно добавить и через `CHECK`, например `CHECK (jsonb_typeof(attrs -> 'tags') = 'array')`.

В EF Core `jsonb`-столбец отображается на вложенный тип через `OwnsOne(…).ToJson()` или на `JsonDocument`/строку, а Npgsql умеет переводить в SQL обращения к его свойствам.

```quiz
id: jsonb-vs-columns
type: choice
prompt: Где лучше хранить статус заказа, по которому фильтруют почти все запросы?
options:
  - "В отдельном столбце с ограничением"
  - "В jsonb-документе заказа"
  - "В json-документе"
  - "В отдельной таблице на каждый статус"
answer: 0
explain: |
  Столбец даёт ограничения, точную статистику и простые индексы. В `jsonb` уходят переменные, заранее неизвестные атрибуты.
variants:
  - prompt: Что из этого — уместное применение jsonb?
    options:
      - "Сохранить сырой ответ платёжного сервиса целиком для разбора споров"
      - "Хранить id покупателя заказа, чтобы связать с таблицей клиентов"
      - "Хранить сумму заказа, по которой строятся отчёты"
      - "Хранить email пользователя для входа"
    answer: 0
    explain: |
      Внешние данные произвольной структуры удобно сохранить как есть. Связи, суммы и поля для поиска — столбцы с типами и ограничениями.
```

```quiz
id: json-vs-jsonb
type: choice
prompt: Когда стоит выбрать тип json, а не jsonb?
options:
  - "Когда нужно сохранить исходный текст в точности: пробелы, порядок и повторы ключей"
  - "Когда нужен поиск с индексами"
  - "Когда документ часто читается"
  - "Всегда, json быстрее"
answer: 0
explain: |
  `jsonb` хранит разобранный документ: быстрее читается и индексируется, но не сохраняет исходное форматирование.
```

:::level middle

### jsonb_path_ops и JSONPath

GIN с классом `jsonb_path_ops` (`USING gin (attrs jsonb_path_ops)`) меньше и быстрее обычного, но поддерживает только `@>` (и JSONPath-операторы `@?`, `@@`), без проверки ключей `?`.

**JSONPath** — язык запросов к документу: `attrs @? '$.tags[*] ? (@ == "sale")'`, `jsonb_path_query(attrs, '$.items[*].price')`. Удобен для сложных условий внутри массивов объектов.

### TOAST

Большие значения (больше ~2 КБ) PostgreSQL сжимает и хранит отдельно (TOAST). Чтение одного ключа из большого документа всё равно распаковывает его целиком, поэтому огромные документы, из которых обычно нужны пара полей, тормозят.

```quiz
id: path-ops
type: choice
level: middle
prompt: Чем GIN-индекс с классом jsonb_path_ops отличается от обычного GIN по jsonb?
options:
  - "Он меньше и быстрее, но поддерживает только поиск вхождения @> (и JSONPath), без операторов ключей ?"
  - "Он поддерживает больше операторов"
  - "Он работает и для json"
  - "Он ускоряет ->>"
answer: 0
explain: |
  `jsonb_path_ops` индексирует хеши путей к значениям, а не отдельные ключи. Если нужны только `@>`, это лучший выбор.
```

:::

::::

::::practice

```quiz
id: filter-task
type: sql
prompt: |
  Таблица `products(id, title, attrs jsonb)`. Выведите `title` и диагональ экрана (`attrs ->> 'screen'`) для товаров с диагональю **не меньше 14**, отсортированные по диагонали **по возрастанию**. У товаров без ключа `screen` диагонали нет. Не забудьте, что `->>` возвращает текст.
setup: |
  CREATE TABLE products (id int PRIMARY KEY, title text NOT NULL, attrs jsonb NOT NULL DEFAULT '{}');
  INSERT INTO products VALUES
      (1, 'Ноутбук Air', '{"screen": 13.3, "cpu": "m2", "tags": ["light"]}'),
      (2, 'Ноутбук Pro', '{"screen": 16, "cpu": "i9", "tags": ["work", "sale"]}'),
      (3, 'Чайник', '{"volume": 1.7, "tags": ["kitchen", "sale"]}'),
      (4, 'Монитор', '{"screen": 27, "tags": ["work"]}'),
      (5, 'Ноутбук Basic', '{"screen": 15.6, "cpu": "i3"}'),
      (6, 'Планшет', '{"screen": 9.7, "tags": ["sale"]}');
solution: |
  SELECT title, attrs ->> 'screen'
  FROM products
  WHERE (attrs ->> 'screen')::numeric >= 14
  ORDER BY (attrs ->> 'screen')::numeric;
ordered: true
explain: |
  Без приведения к числу и сравнение, и сортировка шли бы по тексту: '9.7' оказалось бы больше '27'. У чайника `->>` даёт `NULL`, и условие его отсекает.
variants:
  - prompt: |
      Таблица `products(id, title, attrs jsonb)`. Выведите названия товаров со скидкой — в массиве `attrs -> 'tags'` есть `"sale"`. Используйте оператор вхождения `@>`, который работает с GIN-индексом. Отсортируйте по названию.
    solution: |
      SELECT title
      FROM products
      WHERE attrs @> '{"tags": ["sale"]}'
      ORDER BY title;
    explain: |
      `@>` проверяет, что в документе есть массив `tags`, содержащий `"sale"`. У «Ноутбука Basic» массива нет вовсе — он не подходит.
```

```quiz
id: tags-task
type: sql
prompt: |
  Таблица `products(id, title, attrs jsonb)`, в `attrs -> 'tags'` — массив тегов. Посчитайте, сколько товаров у каждого тега: выведите тег и число товаров, отсортированные по убыванию числа, а при равенстве — по тегу. Разверните массив функцией `jsonb_array_elements_text` в `FROM`.
setup: |
  CREATE TABLE products (id int PRIMARY KEY, title text NOT NULL, attrs jsonb NOT NULL DEFAULT '{}');
  INSERT INTO products VALUES
      (1, 'Ноутбук Air', '{"screen": 13.3, "cpu": "m2", "tags": ["light"]}'),
      (2, 'Ноутбук Pro', '{"screen": 16, "cpu": "i9", "tags": ["work", "sale"]}'),
      (3, 'Чайник', '{"volume": 1.7, "tags": ["kitchen", "sale"]}'),
      (4, 'Монитор', '{"screen": 27, "tags": ["work"]}'),
      (5, 'Ноутбук Basic', '{"screen": 15.6, "cpu": "i3"}'),
      (6, 'Планшет', '{"screen": 9.7, "tags": ["sale"]}');
solution: |
  SELECT tag, COUNT(*)
  FROM products p, jsonb_array_elements_text(p.attrs -> 'tags') AS tag
  GROUP BY tag
  ORDER BY COUNT(*) DESC, tag;
ordered: true
explain: |
  Функция в `FROM` разворачивает массив каждого товара в строки — по строке на тег. Дальше обычная группировка. У «Ноутбука Basic» тегов нет, `jsonb_array_elements_text(NULL)` не даёт строк.
variants:
  - prompt: |
      Таблица `products(id, title, attrs jsonb)`, в `attrs -> 'tags'` — массив тегов. Для каждого тега соберите JSON-массив названий товаров в алфавитном порядке (`jsonb_agg(title ORDER BY title)`). Разверните теги функцией `jsonb_array_elements_text` в `FROM`. Выведите тег и массив, отсортированные по тегу.
    solution: |
      SELECT tag, jsonb_agg(p.title ORDER BY p.title)
      FROM products p, jsonb_array_elements_text(p.attrs -> 'tags') AS tag
      GROUP BY tag
      ORDER BY tag;
    explain: |
      Сначала массив тегов каждого товара разворачивается в строки, потом строки группируются по тегу, и `jsonb_agg` собирает названия группы обратно в массив — как `string_agg`, но в JSON.
```

::::

::::traps

- **Почти всегда `jsonb`**, не `json`.
- **`->` даёт jsonb, `->>` — text.** Для сравнения строк и вывода — `->>`.
- **Числа и даты из `->>` приводить**: `'10' > '9'` — ложь.
- **Массивы нумеруются с нуля.**
- **GIN ускоряет `@>` и `?`, но не `->> = …`** — для этого индекс по выражению.
- **`?` проверяет ключ**, даже если значение `null`.
- **Изменение одного ключа переписывает весь документ.**
- **Связи и важные для запросов поля — столбцами**, переменная часть — `jsonb`.

::::

::::summary

```quiz
id: jsonb-recall
type: recall
prompt: Как работать с jsonb в PostgreSQL и когда его использовать?
answer: |
  **Типы:** `json` — исходный текст; `jsonb` — разобранный двоичный (ключи упорядочены, дубли схлопнуты, индексы) — выбирают почти всегда.
  **Операторы:** `->` (jsonb), `->>` (text), `#>`/`#>>` (по пути), массивы с нуля; нет ключа — NULL. Текст для сравнения чисел приводить: `(attrs ->> 'price')::numeric`.
  **Изменение:** `||` (объединить), `-` (удалить ключ), `jsonb_set`; переписывается весь документ.
  **Поиск:** `@>` (содержит), `?`, `?|`, `?&` (ключи). **GIN** `USING gin (attrs)` ускоряет их, но не `->> = …` — для него индекс по выражению `((attrs ->> 'cpu'))`.
  **Функции:** `jsonb_array_elements(_text)`, `jsonb_each(_text)` в FROM (неявный LATERAL), `jsonb_build_object`, `jsonb_agg`.
  **Когда:** переменные атрибуты, сырые внешние данные, документы целиком. Не для связей (нет FK) и не для полей фильтров/отчётов — столбцы с ограничениями и статистикой.
  **Middle:** `jsonb_path_ops` — меньше, только `@>`/JSONPath; JSONPath `@?`, `jsonb_path_query`; TOAST — большой документ распаковывается целиком.
```

::::

::::test

```quiz
id: test-json-types
type: choice
part: "Тип jsonb и операторы"
prompt: Чем jsonb отличается от json?
options:
  - "jsonb хранит разобранный двоичный документ и поддерживает индексы; json — исходный текст"
  - "jsonb хранит только массивы"
  - "json поддерживает GIN-индексы, а jsonb нет"
  - "Ничем, это синонимы"
answer: 0
explain: |
  За счёт разбора при вставке `jsonb` быстрее читается и поддерживает операторы поиска и индексы.
```

```quiz
id: test-dup-keys
type: choice
part: "Тип jsonb и операторы"
prompt: "Что останется после вставки '{\"a\": 1, \"a\": 2}' в столбец jsonb?"
options:
  - "{\"a\": 2} — из повторяющихся ключей остаётся последний"
  - "{\"a\": 1, \"a\": 2}"
  - "{\"a\": 1}"
  - "Ошибка вставки"
answer: 0
explain: |
  `jsonb` хранит объект с уникальными ключами. Тип `json` сохранил бы исходный текст с повтором.
```

```quiz
id: test-missing-key
type: choice
part: "Тип jsonb и операторы"
prompt: Что вернёт attrs ->> 'color', если ключа color в документе нет?
options:
  - "NULL"
  - "Пустую строку"
  - "Ошибку"
  - "Строку 'null'"
answer: 0
explain: |
  Отсутствующий ключ даёт `NULL`, как отсутствующее значение. Ошибки нет, поэтому опечатка в имени ключа молча возвращает пустоту.
```

```quiz
id: test-sort-bug
type: find-bug
lang: sql
part: "Тип jsonb и операторы"
prompt: Запрос должен вывести товары от дешёвых к дорогим, но товар за 1000 оказывается раньше товара за 200. В какой строке ошибка?
code: |
  SELECT title, attrs ->> 'price' AS price
  FROM products
  WHERE attrs ? 'price'
  ORDER BY attrs ->> 'price';
answer: 4
explain: |
  `->>` возвращает текст, и сортировка идёт посимвольно: '1000' меньше '200'. Нужно `ORDER BY (attrs ->> 'price')::numeric`.
```

```quiz
id: test-merge
type: output
lang: sql
part: "Тип jsonb и операторы"
prompt: Что вернёт запрос? Введите число.
code: |
  SELECT ('{"a": 1, "b": 2}'::jsonb || '{"b": 5, "c": 3}') ->> 'b';
answer: "5"
explain: |
  При объединении `||` значения ключей справа заменяют значения слева.
```

```quiz
id: test-contains
type: choice
part: "Поиск и индексы"
prompt: "Что проверяет условие attrs @> '{\"cpu\": \"i5\"}'?"
options:
  - "Что в документе есть ключ cpu со значением \"i5\""
  - "Что документ равен {\"cpu\": \"i5\"} целиком"
  - "Что в документе есть ключ i5"
  - "Что значение cpu начинается с i5"
answer: 0
explain: |
  `@>` — «содержит»: другие ключи в документе могут быть, главное, чтобы указанная часть входила в него.
```

```quiz
id: test-gin-ops
type: multi
part: "Поиск и индексы"
prompt: Какие условия может ускорить GIN-индекс USING gin (attrs)?
options:
  - "attrs @> '{\"color\": \"red\"}'"
  - "attrs ? 'color'"
  - "attrs ?| array['color', 'size']"
  - "attrs ->> 'color' = 'red'"
answer: [0, 1, 2]
explain: |
  Для `->> = …` нужен отдельный индекс по выражению `((attrs ->> 'color'))`.
```

```quiz
id: test-unnest
type: choice
part: "Поиск и индексы"
prompt: Какая функция превращает каждый элемент JSON-массива в отдельную строку результата?
options:
  - "jsonb_array_elements"
  - "jsonb_agg"
  - "jsonb_build_object"
  - "jsonb_set"
answer: 0
explain: |
  `jsonb_agg` делает обратное — собирает строки в массив.
```

```quiz
id: test-agg
type: output
lang: sql
part: "Поиск и индексы"
prompt: Что вернёт запрос? Введите число.
code: |
  WITH t(x) AS (VALUES (3), (1), (2))
  SELECT jsonb_array_length(jsonb_agg(x)) FROM t;
answer: "3"
explain: |
  `jsonb_agg` собирает значения группы в массив, здесь из трёх элементов.
```

```quiz
id: test-fk-json
type: choice
part: "Когда jsonb уместен"
prompt: Почему id покупателя заказа не хранят внутри jsonb-документа заказа?
options:
  - "Внутри документа нельзя поставить внешний ключ, и база не проверит, что покупатель существует"
  - "jsonb не умеет хранить числа"
  - "Документ станет слишком большим"
  - "Так хранить можно, разницы нет"
answer: 0
explain: |
  Связи между сущностями — столбцами с внешними ключами. `jsonb` — для переменной части данных.
```

```quiz
id: test-json-good
type: choice
part: "Когда jsonb уместен"
prompt: Что из этого — хороший кандидат для столбца jsonb?
options:
  - "Пользовательские настройки интерфейса: набор ключей разный и меняется"
  - "Дата создания заказа для отчётов по месяцам"
  - "Ссылка на категорию товара"
  - "Пароль пользователя"
answer: 0
explain: |
  Настройки читаются и пишутся целиком, а их состав заранее неизвестен.
```

```quiz
id: test-path-ops
type: choice
part: "Когда jsonb уместен"
level: middle
prompt: Какой оператор НЕ поддерживает GIN-индекс с классом jsonb_path_ops?
options:
  - "? (наличие ключа)"
  - "@> (вхождение)"
  - "@? (JSONPath)"
  - "@@ (JSONPath-условие)"
answer: 0
explain: |
  `jsonb_path_ops` хранит хеши путей к значениям и не умеет отвечать, есть ли отдельный ключ.
```

```quiz
id: test-toast
type: choice
part: "Когда jsonb уместен"
level: middle
prompt: Почему чтение одного ключа из документа размером 500 КБ медленное?
options:
  - "Большое значение хранится сжатым отдельно (TOAST) и распаковывается целиком"
  - "jsonb читает ключи по порядку с конца"
  - "PostgreSQL запрещает документы больше 100 КБ"
  - "->> всегда медленный"
answer: 0
explain: |
  Если из огромного документа обычно нужны пара полей, их выносят в столбцы.
```

::::
